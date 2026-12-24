#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <commdlg.h>
#include <objidl.h>
#include <gdiplus.h>
#include <stdint.h>
#include <stdlib.h>
#include <string.h>
#include <stdio.h>
#include <string>
#include <vector>
#include <atomic>
#include <mutex>

#pragma comment(lib, "comdlg32.lib")
#pragma comment(lib, "gdiplus.lib")
#pragma comment(lib, "ole32.lib")
#pragma comment(lib, "user32.lib")

extern "C" {

typedef void (*SunbirdReply)(void* slot, const uint8_t* bytes, size_t len);
typedef void (*SunbirdDrawCallback)(size_t renderer, int32_t entering);

struct SunbirdApi {
    uint32_t version;
    size_t context;
    void (*log)(size_t context, uint32_t level, const uint8_t* text, size_t len);
    int32_t (*hook)(size_t context, void* target, void* detour, void** original);
    int32_t (*unhook)(size_t context, void* target);
    int32_t (*query)(size_t context, const uint8_t* what, size_t len, SunbirdReply reply, void* slot);
    int32_t (*observe_draw)(size_t context, SunbirdDrawCallback callback);
    void (*redraw)(size_t context);
};

} // extern "C"

static std::mutex g_mu;
static std::string g_home_utf8;
static std::string g_status = "IDLE";
static std::atomic<bool> g_picking(false);

static void home_reply_cb(void* slot, const uint8_t* bytes, size_t len) {
    if (!slot || !bytes || len == 0) return;
    std::string* out = static_cast<std::string*>(slot);
    out->assign(reinterpret_cast<const char*>(bytes), len);
}

static std::wstring utf8_to_wide(const std::string& s) {
    if (s.empty()) return std::wstring();
    int n = MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)s.size(), nullptr, 0);
    if (n <= 0) return std::wstring();
    std::wstring w(n, L'\0');
    MultiByteToWideChar(CP_UTF8, 0, s.data(), (int)s.size(), &w[0], n);
    return w;
}

static std::string wide_to_utf8(const std::wstring& w) {
    if (w.empty()) return std::string();
    int n = WideCharToMultiByte(CP_UTF8, 0, w.data(), (int)w.size(), nullptr, 0, nullptr, nullptr);
    if (n <= 0) return std::string();
    std::string s(n, '\0');
    WideCharToMultiByte(CP_UTF8, 0, w.data(), (int)w.size(), &s[0], n, nullptr, nullptr);
    return s;
}

static std::string json_get_str(const std::string& json, const char* key, const char* def) {
    std::string pat = std::string("\"") + key + "\"";
    size_t p = json.find(pat);
    if (p == std::string::npos) return def;
    p = json.find(':', p + pat.size());
    if (p == std::string::npos) return def;
    p++;
    while (p < json.size() && (json[p] == ' ' || json[p] == '\t' || json[p] == '\r' || json[p] == '\n')) p++;
    if (p >= json.size()) return def;
    if (json[p] == '"') {
        size_t e = json.find('"', p + 1);
        if (e == std::string::npos) return def;
        return json.substr(p + 1, e - p - 1);
    }
    size_t e = p;
    while (e < json.size() && json[e] != ',' && json[e] != '}' && json[e] != ' ' && json[e] != '\r' && json[e] != '\n') e++;
    return (e > p) ? json.substr(p, e - p) : def;
}

static std::string sanitize_hex(const std::string& raw) {
    if (raw.size() == 7 && raw[0] == '#') {
        bool ok = true;
        for (size_t i = 1; i < 7; i++) {
            char c = raw[i];
            if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F'))) {
                ok = false; break;
            }
        }
        if (ok) return raw;
    }
    return "#f97316";
}

static std::string sanitize_num(const std::string& raw, double lo, double hi, const char* def) {
    if (raw.empty()) return def;
    char* endp = nullptr;
    double v = strtod(raw.c_str(), &endp);
    if (!endp || endp == raw.c_str()) return def;
    if (v < lo) v = lo;
    if (v > hi) v = hi;
    char buf[32];
    snprintf(buf, sizeof(buf), "%.2f", v);
    return buf;
}

static bool get_encoder_clsid(const WCHAR* mime, CLSID* out_clsid) {
    UINT num = 0, size = 0;
    if (Gdiplus::GetImageEncodersSize(&num, &size) != Gdiplus::Ok || size == 0) return false;
    std::vector<uint8_t> buf(size);
    auto* info = reinterpret_cast<Gdiplus::ImageCodecInfo*>(buf.data());
    if (Gdiplus::GetImageEncoders(num, size, info) != Gdiplus::Ok) return false;
    for (UINT i = 0; i < num; i++) {
        if (info[i].MimeType && wcscmp(info[i].MimeType, mime) == 0) {
            *out_clsid = info[i].Clsid;
            return true;
        }
    }
    return false;
}

static bool write_file_atomic(const std::wstring& path, const void* data, size_t len) {
    std::wstring tmp = path + L".tmp";
    HANDLE h = CreateFileW(tmp.c_str(), GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (h == INVALID_HANDLE_VALUE) return false;
    DWORD written = 0;
    BOOL ok = (len == 0) || (WriteFile(h, data, (DWORD)len, &written, nullptr) && written == (DWORD)len);
    CloseHandle(h);
    if (!ok) {
        DeleteFileW(tmp.c_str());
        return false;
    }
    if (!MoveFileExW(tmp.c_str(), path.c_str(), MOVEFILE_REPLACE_EXISTING | MOVEFILE_WRITE_THROUGH)) {
        CopyFileW(tmp.c_str(), path.c_str(), FALSE);
        DeleteFileW(tmp.c_str());
    }
    return true;
}

static std::string build_theme_css(
    const std::string& display_name,
    const std::string& img_file,
    const std::string& dim,
    const std::string& panel,
    const std::string& accent,
    const std::string& glow,
    const std::string& tint,
    bool is_en
) {
    std::string css;
    css.reserve(6144);
    css += "/**\n";
    css += " * @name " + display_name + "\n";
    css += is_en ? " * @description Ember custom wallpaper and colors\n"
                 : " * @description Ember 背景與配色主題\n";
    css += " * @author Ember\n";
    css += " * @version 2.3.0\n";
    css += " * @mode dark\n";
    css += " * @image " + img_file + "\n";
    css += " * @param dim number " + dim + " 0.10..0.85 " + (is_en ? "Background Dim" : "背景暗度") + "\n";
    css += " * @param panel number " + panel + " 0.00..0.85 " + (is_en ? "Box Opacity" : "框體暗度") + "\n";
    css += " * @param accent color " + accent + " " + (is_en ? "Accent Color" : "主題配色") + "\n";
    css += " * @param glow number " + glow + " 0.00..0.30 " + (is_en ? "Edge Glow" : "邊緣微光") + "\n";
    css += " * @param tint number " + tint + " 0.00..0.35 " + (is_en ? "Color Tint" : "色調融合") + "\n";
    css += " */\n\n";
    css +=
":root {\n"
"  --bg-tertiary: rgba(0, 0, 0, var(--param-panel));\n"
"  --bg-secondary: rgba(0, 0, 0, var(--param-panel));\n"
"  --bg-primary: rgba(0, 0, 0, var(--param-panel));\n"
"  --bg-elevated: color-mix(in hsl, var(--param-accent) 10%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --app-frame-background: rgba(0, 0, 0, var(--param-panel));\n"
"  --app-frame-border: color-mix(in hsl, var(--param-accent) 24%, transparent);\n"
"  --background-base-lowest: rgba(0, 0, 0, var(--param-panel));\n"
"  --background-base-lower: rgba(0, 0, 0, var(--param-panel));\n"
"  --background-base-low: rgba(0, 0, 0, var(--param-panel));\n"
"  --background-secondary-alt: rgba(0, 0, 0, var(--param-panel));\n"
"  --chat-background: rgba(0, 0, 0, var(--param-panel));\n"
"  --chat-background-default: rgba(0, 0, 0, var(--param-panel));\n"
"  --home-background: rgba(0, 0, 0, var(--param-panel));\n"
"  --standalone-channel-content-background: rgba(0, 0, 0, var(--param-panel));\n"
"  --standalone-channel-header-border: color-mix(in hsl, var(--param-accent) 22%, transparent);\n"
"  --panel-bg: color-mix(in hsl, var(--param-accent) 8%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --tab-bar-background: rgba(0, 0, 0, var(--param-panel));\n"
"  --channel-background-default: rgba(0, 0, 0, var(--param-panel));\n"
"  --interactive-background-default: transparent;\n"
"  --interactive-background-hover: color-mix(in hsl, var(--param-accent) 16%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --interactive-background-selected: color-mix(in hsl, var(--param-accent) 26%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --interactive-background-active: color-mix(in hsl, var(--param-accent) 34%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --interactive-accent-background-default: transparent;\n"
"  --interactive-accent-background-hover: color-mix(in hsl, var(--param-accent) 22%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --interactive-accent-background-selected: color-mix(in hsl, var(--param-accent) 32%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --interactive-accent-background-active: color-mix(in hsl, var(--param-accent) 40%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --background-mod-muted: rgba(0, 0, 0, var(--param-panel));\n"
"  --background-mod-subtle: color-mix(in hsl, var(--param-accent) 12%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --background-mod-normal: color-mix(in hsl, var(--param-accent) 20%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --background-mod-strong: color-mix(in hsl, var(--param-accent) 28%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --background-modifier-hover: color-mix(in hsl, var(--param-accent) 16%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --background-modifier-selected: color-mix(in hsl, var(--param-accent) 26%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --background-modifier-active: color-mix(in hsl, var(--param-accent) 34%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --message-background-hover: color-mix(in hsl, var(--param-accent) 10%, transparent);\n"
"  --tablerow-background-default: rgba(0, 0, 0, var(--param-panel));\n"
"  --tablerow-background-pressed: color-mix(in hsl, var(--param-accent) 22%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --voice-channel-user-limit-background: color-mix(in hsl, var(--param-accent) 14%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --voice-channel-user-limit-accent-background: color-mix(in hsl, var(--param-accent) 28%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --channeltextarea-background: color-mix(in hsl, var(--param-accent) 10%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --chat-input-background: color-mix(in hsl, var(--param-accent) 10%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --chat-input-container-background: color-mix(in hsl, var(--param-accent) 10%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --redesign-chat-input-background: color-mix(in hsl, var(--param-accent) 10%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --share-chat-input-background: color-mix(in hsl, var(--param-accent) 10%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --chat-banner-bg: color-mix(in hsl, var(--param-accent) 16%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --input-background-default: color-mix(in hsl, var(--param-accent) 10%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --control-secondary-background-default: color-mix(in hsl, var(--param-accent) 10%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --control-secondary-background-hover: color-mix(in hsl, var(--param-accent) 18%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --control-secondary-background-active: color-mix(in hsl, var(--param-accent) 26%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --control-secondary-border-default: color-mix(in hsl, var(--param-accent) 24%, transparent);\n"
"  --control-secondary-border-hover: color-mix(in hsl, var(--param-accent) 44%, transparent);\n"
"  --control-secondary-border-active: var(--param-accent);\n"
"  --control-icon-only-background-hover: color-mix(in hsl, var(--param-accent) 18%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --control-icon-only-background-active: color-mix(in hsl, var(--param-accent) 28%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --redesign-button-tertiary-background: color-mix(in hsl, var(--param-accent) 10%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --redesign-button-tertiary-pressed-background: color-mix(in hsl, var(--param-accent) 22%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --togglebutton-background-selected: color-mix(in hsl, var(--param-accent) 28%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --togglebutton-background-selected-hover: color-mix(in hsl, var(--param-accent) 36%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --togglebutton-background-selected-active: color-mix(in hsl, var(--param-accent) 44%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --togglebutton-border-selected: color-mix(in hsl, var(--param-accent) 55%, transparent);\n"
"  --togglebutton-border-active: var(--param-accent);\n"
"  --card-background-default: color-mix(in hsl, var(--param-accent) 8%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --card-primary-bg: color-mix(in hsl, var(--param-accent) 8%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --card-primary-pressed-bg: color-mix(in hsl, var(--param-accent) 18%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --card-secondary-bg: color-mix(in hsl, var(--param-accent) 6%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --card-secondary-pressed-bg: color-mix(in hsl, var(--param-accent) 16%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --card-secondary-background-default: color-mix(in hsl, var(--param-accent) 6%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --card-secondary-background-active: color-mix(in hsl, var(--param-accent) 20%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --card-muted-bg: color-mix(in hsl, var(--param-accent) 6%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --card-muted-pressed-bg: color-mix(in hsl, var(--param-accent) 14%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --guild-folder-background: color-mix(in hsl, var(--param-accent) 12%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --embed-background: color-mix(in hsl, var(--param-accent) 8%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --embed-background-alternate: color-mix(in hsl, var(--param-accent) 12%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --background-code: color-mix(in hsl, var(--param-accent) 6%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --reaction-background-default: color-mix(in hsl, var(--param-accent) 8%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --reaction-background-hover: color-mix(in hsl, var(--param-accent) 18%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --reaction-background-active: color-mix(in hsl, var(--param-accent) 26%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --reaction-background-reacted-default: color-mix(in hsl, var(--param-accent) 24%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --reaction-background-reacted-hover: color-mix(in hsl, var(--param-accent) 34%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --reaction-border-default: color-mix(in hsl, var(--param-accent) 22%, transparent);\n"
"  --reaction-border-hover: color-mix(in hsl, var(--param-accent) 42%, transparent);\n"
"  --reaction-border-reacted-default: color-mix(in hsl, var(--param-accent) 55%, transparent);\n"
"  --user-profile-background-hover: color-mix(in hsl, var(--param-accent) 18%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --user-profile-overlay-background: color-mix(in hsl, var(--param-accent) 8%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --user-profile-overlay-background-hover: color-mix(in hsl, var(--param-accent) 16%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --background-surface-high: color-mix(in hsl, var(--param-accent) 10%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --bg-surface-raised: color-mix(in hsl, var(--param-accent) 10%, rgba(0, 0, 0, var(--param-panel)));\n"
"  --background-surface-higher: color-mix(in hsl, var(--param-accent) 10%, rgba(14, 18, 24, 0.86));\n"
"  --background-surface-highest: color-mix(in hsl, var(--param-accent) 12%, rgba(18, 23, 30, 0.90));\n"
"  --modal-background: color-mix(in hsl, var(--param-accent) 8%, rgba(14, 17, 22, 0.90));\n"
"  --modal-footer-background: color-mix(in hsl, var(--param-accent) 6%, rgba(10, 13, 18, 0.92));\n"
"  --accent-color: var(--param-accent);\n"
"  --ui-border-color: color-mix(in hsl, var(--param-accent) 28%, transparent);\n"
"  --border-subtle: color-mix(in hsl, var(--param-accent) 22%, transparent);\n"
"  --border-normal: color-mix(in hsl, var(--param-accent) 32%, transparent);\n"
"  --border-strong: color-mix(in hsl, var(--param-accent) 52%, transparent);\n"
"  --border-focus: var(--param-accent);\n"
"  --chat-border: color-mix(in hsl, var(--param-accent) 22%, transparent);\n"
"  --card-border-default: color-mix(in hsl, var(--param-accent) 24%, transparent);\n"
"  --input-border-default: color-mix(in hsl, var(--param-accent) 26%, transparent);\n"
"  --input-border-hover: color-mix(in hsl, var(--param-accent) 46%, transparent);\n"
"  --input-border-active: var(--param-accent);\n"
"  --text-normal: #ffffff;\n"
"  --text-muted: #c8c8c8;\n"
"}\n\n"
"@shader background {\n"
"  @fragment\n"
"  fn main(@builtin(position) pos: vec4f) -> @location(0) vec4f {\n"
"    let tex = sunbird_image(sunbird_cover(pos.xy));\n"
"    let brightness = clamp(1.0 - sunbird.param.dim, 0.12, 0.95);\n"
"    var rgb = tex.rgb;\n"
"    if (sunbird.param.tint > 0.001) {\n"
"      rgb = mix(rgb, sunbird.param.accent, min(sunbird.param.tint, 0.45));\n"
"    }\n"
"    rgb = rgb * brightness;\n"
"    if (sunbird.param.glow > 0.001) {\n"
"      let d = (pos.xy / max(sunbird.resolution, vec2f(1.0)) - vec2f(0.5, 0.5)) * vec2f(1.15, 1.0);\n"
"      let edge = smoothstep(0.0625, 0.8464, dot(d, d)) * sunbird.param.glow;\n"
"      rgb = rgb + sunbird.param.accent * (edge * 0.45);\n"
"    }\n"
"    return vec4f(clamp(rgb, vec3f(0.0), vec3f(1.0)), 1.0);\n"
"  }\n"
"}\n";
    return css;
}

struct PickArgs {
    std::string json;
};

static DWORD WINAPI pick_worker(LPVOID param) {
    PickArgs* pa = static_cast<PickArgs*>(param);
    std::string opts = pa ? pa->json : "";
    delete pa;

    CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);
    Gdiplus::GdiplusStartupInput gdipIn;
    ULONG_PTR gdipToken = 0;
    Gdiplus::GdiplusStartup(&gdipToken, &gdipIn, nullptr);

    std::string result = "CANCEL";
    do {
        bool is_en = (json_get_str(opts, "lang", "zh") == "en");
        WCHAR file_buf[4096] = { 0 };
        OPENFILENAMEW ofn = { 0 };
        ofn.lStructSize = sizeof(ofn);
        ofn.hwndOwner = nullptr;
        ofn.lpstrFile = file_buf;
        ofn.nMaxFile = (DWORD)(sizeof(file_buf) / sizeof(WCHAR));
        ofn.lpstrFilter = is_en
            ? L"Images (*.png;*.jpg;*.jpeg;*.bmp)\0*.png;*.jpg;*.jpeg;*.bmp\0Theme CSS (*.theme.css;*.css)\0*.theme.css;*.css\0All Files (*.*)\0*.*\0"
            : L"背景圖片 (*.png;*.jpg;*.jpeg;*.bmp)\0*.png;*.jpg;*.jpeg;*.bmp\0主題檔 (*.theme.css;*.css)\0*.theme.css;*.css\0所有檔案 (*.*)\0*.*\0";
        ofn.nFilterIndex = 1;
        ofn.lpstrTitle = is_en ? L"Ember - Select Background Image or Theme" : L"Ember - 選擇背景圖片或主題檔";
        ofn.Flags = OFN_PATHMUSTEXIST | OFN_FILEMUSTEXIST | OFN_NOCHANGEDIR | OFN_EXPLORER;

        if (!GetOpenFileNameW(&ofn)) {
            result = "CANCEL";
            break;
        }

        std::string home_copy;
        {
            std::lock_guard<std::mutex> lk(g_mu);
            home_copy = g_home_utf8;
        }
        if (home_copy.empty()) {
            result = "ERR:Sunbird home not initialized";
            break;
        }

        std::wstring themes_dir = utf8_to_wide(home_copy) + L"\\themes";
        CreateDirectoryW(themes_dir.c_str(), nullptr);

        // Read original file bytes to inspect format & size
        HANDLE hf = CreateFileW(file_buf, GENERIC_READ, FILE_SHARE_READ, nullptr, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, nullptr);
        if (hf == INVALID_HANDLE_VALUE) {
            result = "ERR:Cannot open selected file";
            break;
        }
        LARGE_INTEGER fsz = { 0 };
        GetFileSizeEx(hf, &fsz);
        if (fsz.QuadPart <= 0 || fsz.QuadPart > 64LL * 1024 * 1024) {
            CloseHandle(hf);
            result = "ERR:File too large (max 64 MB)";
            break;
        }
        std::vector<uint8_t> raw((size_t)fsz.QuadPart);
        DWORD rd = 0;
        BOOL rd_ok = ReadFile(hf, raw.data(), (DWORD)raw.size(), &rd, nullptr) && rd == (DWORD)raw.size();
        CloseHandle(hf);
        if (!rd_ok) {
            result = "ERR:Failed reading file";
            break;
        }

        // Check if user selected a .theme.css / .css file to import directly
        std::wstring chosen_w(file_buf);
        std::wstring lower_w = chosen_w;
        for (WCHAR& ch : lower_w) { if (ch >= L'A' && ch <= L'Z') ch = (WCHAR)(ch - L'A' + L'a'); }
        if (lower_w.size() >= 4 && lower_w.compare(lower_w.size() - 4, 4, L".css") == 0) {
            if (raw.size() > 4 * 1024 * 1024) {
                result = "ERR:Theme CSS too large (max 4 MB)";
                break;
            }
            size_t slash = chosen_w.find_last_of(L"\\/");
            std::wstring fname_w = (slash == std::wstring::npos) ? chosen_w : chosen_w.substr(slash + 1);
            std::wstring lower_fn = fname_w;
            for (WCHAR& ch : lower_fn) { if (ch >= L'A' && ch <= L'Z') ch = (WCHAR)(ch - L'A' + L'a'); }
            if (lower_fn.size() < 10 || lower_fn.compare(lower_fn.size() - 10, 10, L".theme.css") != 0) {
                fname_w = fname_w.substr(0, fname_w.size() - 4) + L".theme.css";
            }
            std::wstring dst_css = themes_dir + L"\\" + fname_w;
            if (!write_file_atomic(dst_css, raw.data(), raw.size())) {
                result = "ERR:Failed to import theme file";
                break;
            }
            result = "DONE:" + wide_to_utf8(fname_w);
            break;
        }

        bool is_png = raw.size() >= 8 && raw[0] == 0x89 && raw[1] == 'P' && raw[2] == 'N' && raw[3] == 'G';
        bool is_jpg = raw.size() >= 3 && raw[0] == 0xFF && raw[1] == 0xD8 && raw[2] == 0xFF;

        std::string out_ext = is_jpg ? ".jpg" : ".png";
        std::vector<uint8_t> final_bytes;
        bool saved_img = false;

        // Decode with GDI+ to validate & optimize >2560px or heavy opaque PNGs (>2 MB)
        Gdiplus::Bitmap src_bmp(file_buf);
        if (src_bmp.GetLastStatus() == Gdiplus::Ok && src_bmp.GetWidth() > 0 && src_bmp.GetHeight() > 0) {
            const UINT MAX_EDGE = 2560;
            UINT w = src_bmp.GetWidth();
            UINT h = src_bmp.GetHeight();
            Gdiplus::PixelFormat pf = src_bmp.GetPixelFormat();
            bool has_alpha = ((pf & PixelFormatAlpha) != 0) && (pf != PixelFormat32bppRGB);
            bool too_big = (w > MAX_EDGE || h > MAX_EDGE);
            bool heavy_png = (is_png && raw.size() > 2 * 1024 * 1024 && !has_alpha);

            if ((is_png || is_jpg) && !too_big && !heavy_png) {
                final_bytes = std::move(raw);
                saved_img = true;
            } else {
                UINT dw = w, dh = h;
                if (too_big) {
                    double scale = (double)MAX_EDGE / (double)(w > h ? w : h);
                    dw = (UINT)(w * scale + 0.5); if (dw < 1) dw = 1;
                    dh = (UINT)(h * scale + 0.5); if (dh < 1) dh = 1;
                }
                Gdiplus::Bitmap dst(dw, dh, has_alpha ? PixelFormat32bppARGB : PixelFormat24bppRGB);
                if (dst.GetLastStatus() == Gdiplus::Ok) {
                    Gdiplus::Graphics g(&dst);
                    g.SetCompositingQuality(Gdiplus::CompositingQualityHighQuality);
                    g.SetInterpolationMode(Gdiplus::InterpolationModeHighQualityBicubic);
                    g.SetSmoothingMode(Gdiplus::SmoothingModeHighQuality);
                    g.SetPixelOffsetMode(Gdiplus::PixelOffsetModeHighQuality);
                    g.DrawImage(&src_bmp, 0, 0, (INT)dw, (INT)dh);

                    CLSID enc;
                    bool use_jpg = !has_alpha && get_encoder_clsid(L"image/jpeg", &enc);
                    if (!use_jpg) get_encoder_clsid(L"image/png", &enc);

                    IStream* mem_stream = nullptr;
                    if (CreateStreamOnHGlobal(nullptr, TRUE, &mem_stream) == S_OK && mem_stream) {
                        Gdiplus::Status st;
                        if (use_jpg) {
                            Gdiplus::EncoderParameters ep;
                            ep.Count = 1;
                            ep.Parameter[0].Guid = Gdiplus::EncoderQuality;
                            ep.Parameter[0].Type = Gdiplus::EncoderParameterValueTypeLong;
                            ep.Parameter[0].NumberOfValues = 1;
                            ULONG quality = 92;
                            ep.Parameter[0].Value = &quality;
                            st = dst.Save(mem_stream, &enc, &ep);
                            out_ext = ".jpg";
                        } else {
                            st = dst.Save(mem_stream, &enc, nullptr);
                            out_ext = ".png";
                        }
                        if (st == Gdiplus::Ok) {
                            HGLOBAL hg = nullptr;
                            if (GetHGlobalFromStream(mem_stream, &hg) == S_OK && hg) {
                                SIZE_T sz = GlobalSize(hg);
                                void* ptr = GlobalLock(hg);
                                if (ptr && sz > 0) {
                                    final_bytes.assign(static_cast<uint8_t*>(ptr), static_cast<uint8_t*>(ptr) + sz);
                                    saved_img = true;
                                }
                                if (ptr) GlobalUnlock(hg);
                            }
                        }
                        mem_stream->Release();
                    }
                }
            }
        } else if (is_png || is_jpg) {
            final_bytes = std::move(raw);
            saved_img = true;
        }

        if (!saved_img || final_bytes.empty()) {
            result = "ERR:Unsupported image format (use PNG, JPG, or BMP)";
            break;
        }

        // Write new image atomically FIRST, then CSS, then clean up older ember-bg-* files
        ULONGLONG ts = GetTickCount64();
        char img_name_buf[64];
        snprintf(img_name_buf, sizeof(img_name_buf), "ember-bg-%llu%s", (unsigned long long)ts, out_ext.c_str());
        std::string img_name(img_name_buf);
        std::wstring img_name_w = utf8_to_wide(img_name);
        std::wstring img_path = themes_dir + L"\\" + img_name_w;
        if (!write_file_atomic(img_path, final_bytes.data(), final_bytes.size())) {
            result = "ERR:Failed to save wallpaper into themes folder";
            break;
        }

        // Build display name from chosen file stem
        size_t slash = chosen_w.find_last_of(L"\\/");
        std::wstring stem_w = (slash == std::wstring::npos) ? chosen_w : chosen_w.substr(slash + 1);
        size_t dot = stem_w.find_last_of(L'.');
        if (dot != std::wstring::npos) stem_w = stem_w.substr(0, dot);
        std::string stem_u8 = wide_to_utf8(stem_w);
        for (char& c : stem_u8) { if (c == '\r' || c == '\n' || c == '*') c = ' '; }
        if (stem_u8.empty()) stem_u8 = "Custom";

        std::string accent = sanitize_hex(json_get_str(opts, "accent", "#f97316"));
        std::string dim = sanitize_num(json_get_str(opts, "dim", "0.48"), 0.10, 0.85, "0.48");
        std::string panel = sanitize_num(json_get_str(opts, "panel", "0.38"), 0.00, 0.85, "0.38");
        std::string glow = sanitize_num(json_get_str(opts, "glow", "0.06"), 0.00, 0.30, "0.06");
        std::string tint = sanitize_num(json_get_str(opts, "tint", "0.00"), 0.00, 0.35, "0.00");

        std::string title = is_en
            ? ("Ember Wallpaper (" + stem_u8 + ")")
            : ("Ember 背景（" + stem_u8 + "）");

        std::string css = build_theme_css(title, img_name, dim, panel, accent, glow, tint, is_en);
        std::wstring css_path = themes_dir + L"\\EmberWallpaper.theme.css";
        if (!write_file_atomic(css_path, css.data(), css.size())) {
            result = "ERR:Failed to write EmberWallpaper.theme.css";
            break;
        }

        // Clean up older ember-bg-* images AFTER new CSS is safely in place
        WIN32_FIND_DATAW fd;
        std::wstring glob = themes_dir + L"\\ember-bg-*";
        HANDLE hf_find = FindFirstFileW(glob.c_str(), &fd);
        if (hf_find != INVALID_HANDLE_VALUE) {
            do {
                if (!(fd.dwFileAttributes & FILE_ATTRIBUTE_DIRECTORY) && img_name_w != fd.cFileName) {
                    DeleteFileW((themes_dir + L"\\" + fd.cFileName).c_str());
                }
            } while (FindNextFileW(hf_find, &fd));
            FindClose(hf_find);
        }

        result = "DONE:EmberWallpaper.theme.css";
    } while (false);

    if (gdipToken) Gdiplus::GdiplusShutdown(gdipToken);
    CoUninitialize();

    {
        std::lock_guard<std::mutex> lk(g_mu);
        g_status = result;
    }
    g_picking.store(false, std::memory_order_release);
    return 0;
}

extern "C" {

__declspec(dllexport) int32_t sunbird_native_init(const SunbirdApi* api) {
    if (!api || api->version != 1 || !api->query) return -1;
    std::string home;
    if (api->query(api->context, reinterpret_cast<const uint8_t*>("home"), 4, home_reply_cb, &home) != 0 || home.empty()) {
        return -2;
    }
    std::lock_guard<std::mutex> lk(g_mu);
    g_home_utf8 = home;
    g_status = "IDLE";
    return 0;
}

__declspec(dllexport) void sunbird_native_unload() {
    std::lock_guard<std::mutex> lk(g_mu);
    g_status = "IDLE";
}

__declspec(dllexport) void start_pick_wallpaper(const uint8_t* arg, size_t len, SunbirdReply reply, void* slot) {
    bool expected = false;
    if (!g_picking.compare_exchange_strong(expected, true)) {
        const char* busy = "BUSY";
        if (reply) reply(slot, reinterpret_cast<const uint8_t*>(busy), 4);
        return;
    }
    {
        std::lock_guard<std::mutex> lk(g_mu);
        g_status = "PENDING";
    }
    auto* pa = new PickArgs();
    if (arg && len > 0) pa->json.assign(reinterpret_cast<const char*>(arg), len);
    HANDLE th = CreateThread(nullptr, 0, pick_worker, pa, 0, nullptr);
    if (!th) {
        delete pa;
        g_picking.store(false, std::memory_order_release);
        const char* err = "ERR:CreateThread failed";
        if (reply) reply(slot, reinterpret_cast<const uint8_t*>(err), strlen(err));
        return;
    }
    CloseHandle(th);
    const char* ok = "STARTED";
    if (reply) reply(slot, reinterpret_cast<const uint8_t*>(ok), 7);
}

__declspec(dllexport) void poll_pick_wallpaper(const uint8_t*, size_t, SunbirdReply reply, void* slot) {
    std::string st;
    {
        std::lock_guard<std::mutex> lk(g_mu);
        st = g_status;
        if (st != "PENDING" && st != "IDLE") {
            g_status = "IDLE";
        }
    }
    if (reply) reply(slot, reinterpret_cast<const uint8_t*>(st.data()), st.size());
}

} // extern "C"
