#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <commdlg.h>
#include <objidl.h>
#include <gdiplus.h>
#include <stdint.h>
#include <stdlib.h>
#include <string.h>
#include <stdio.h>
#include <math.h>
#include <string>
#include <vector>
#include <atomic>
#include <mutex>

#pragma comment(lib, "comdlg32.lib")
#pragma comment(lib, "gdi32.lib")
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

// 2D 全彩彩虹調色盤（「編輯色彩」）的獨立執行緒與即時預覽狀態喔
static std::mutex g_color_mu;
static std::string g_color_status = "IDLE";
static std::string g_color_live_hex;
static bool g_color_dirty = false;
static std::atomic<bool> g_color_picking(false);
static std::atomic<HWND> g_color_hwnd(nullptr);
static std::atomic<bool> g_unloading(false);
static HANDLE g_color_thread = nullptr;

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
    HMODULE self_mod = nullptr;
};

// 增加自身 DLL 模組參考計數，確保執行緒未結束前即使插件重載也不會被卸載閃退喔
static HMODULE hold_self_module() {
    HMODULE hmod = nullptr;
    GetModuleHandleExW(
        GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS,
        reinterpret_cast<LPCWSTR>(&hold_self_module),
        &hmod);
    return hmod;
}

static DWORD WINAPI pick_worker(LPVOID param) {
    HMODULE self_mod = nullptr;
    {
        PickArgs* pa = static_cast<PickArgs*>(param);
        std::string opts = pa ? pa->json : "";
        self_mod = pa ? pa->self_mod : nullptr;
        delete pa;

        CoInitializeEx(nullptr, COINIT_APARTMENTTHREADED);
        Gdiplus::GdiplusStartupInput gdipIn;
        ULONG_PTR gdipToken = 0;
        bool gdipOk = (Gdiplus::GdiplusStartup(&gdipToken, &gdipIn, nullptr) == Gdiplus::Ok);

        std::string result = "CANCEL";
        do {
            if (g_unloading.load(std::memory_order_acquire)) {
                result = "CANCEL";
                break;
            }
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
            if (g_unloading.load(std::memory_order_acquire)) {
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

        // Decode with GDI+ to validate & optimize oversized images (RAM-aware 1920px cap on <=8.5GB systems)
        if (gdipOk) {
            Gdiplus::Bitmap src_bmp(file_buf);
            if (src_bmp.GetLastStatus() == Gdiplus::Ok && src_bmp.GetWidth() > 0 && src_bmp.GetHeight() > 0) {
                MEMORYSTATUSEX msx = {};
                msx.dwLength = sizeof(msx);
                bool low_ram = (GlobalMemoryStatusEx(&msx) && msx.ullTotalPhys > 0 &&
                                (double)msx.ullTotalPhys <= 8.5 * 1024.0 * 1024.0 * 1024.0);
                const UINT MAX_EDGE = low_ram ? 1920 : 2560;
                const size_t PNG_CAP = low_ram ? (1024 * 1024) : (2 * 1024 * 1024);
                UINT w = src_bmp.GetWidth();
                UINT h = src_bmp.GetHeight();
                Gdiplus::PixelFormat pf = src_bmp.GetPixelFormat();
                bool has_alpha = ((pf & PixelFormatAlpha) != 0) && (pf != PixelFormat32bppRGB);
                bool too_big = (w > MAX_EDGE || h > MAX_EDGE);
                bool heavy_png = (is_png && raw.size() > PNG_CAP && !has_alpha);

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
            }
        }
        if (!saved_img && (is_png || is_jpg)) {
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

        if (!g_unloading.load(std::memory_order_acquire)) {
            std::lock_guard<std::mutex> lk(g_mu);
            g_status = result;
        }
        g_picking.store(false, std::memory_order_release);
    }
    if (self_mod) FreeLibraryAndExitThread(self_mod, 0);
    return 0;
}

// ==================== 2D 全彩彩虹調色盤（「編輯色彩」）原生視窗 ====================

static inline double clamp_d(double v, double lo, double hi) {
    return v < lo ? lo : (v > hi ? hi : v);
}

static void hsv_to_rgb(double h, double s, double v, uint8_t& r, uint8_t& g, uint8_t& b) {
    h = fmod(h, 360.0);
    if (h < 0.0) h += 360.0;
    s = clamp_d(s, 0.0, 1.0);
    v = clamp_d(v, 0.0, 1.0);
    double c = v * s;
    double x = c * (1.0 - fabs(fmod(h / 60.0, 2.0) - 1.0));
    double m = v - c;
    double rf = 0.0, gf = 0.0, bf = 0.0;
    if (h < 60.0)       { rf = c; gf = x; bf = 0; }
    else if (h < 120.0) { rf = x; gf = c; bf = 0; }
    else if (h < 180.0) { rf = 0; gf = c; bf = x; }
    else if (h < 240.0) { rf = 0; gf = x; bf = c; }
    else if (h < 300.0) { rf = x; gf = 0; bf = c; }
    else                { rf = c; gf = 0; bf = x; }
    int ri = (int)floor((rf + m) * 255.0 + 0.5);
    int gi = (int)floor((gf + m) * 255.0 + 0.5);
    int bi = (int)floor((bf + m) * 255.0 + 0.5);
    r = (uint8_t)(ri < 0 ? 0 : (ri > 255 ? 255 : ri));
    g = (uint8_t)(gi < 0 ? 0 : (gi > 255 ? 255 : gi));
    b = (uint8_t)(bi < 0 ? 0 : (bi > 255 ? 255 : bi));
}

static void rgb_to_hsv(uint8_t r, uint8_t g, uint8_t b, double& h, double& s, double& v) {
    double rf = r / 255.0, gf = g / 255.0, bf = b / 255.0;
    double mx = rf > gf ? (rf > bf ? rf : bf) : (gf > bf ? gf : bf);
    double mn = rf < gf ? (rf < bf ? rf : bf) : (gf < bf ? gf : bf);
    double d = mx - mn;
    v = mx;
    s = (mx > 1e-6) ? (d / mx) : 0.0;
    if (d <= 1e-6) {
        h = 0.0;
    } else if (mx == rf) {
        h = 60.0 * fmod((gf - bf) / d, 6.0);
        if (h < 0.0) h += 360.0;
    } else if (mx == gf) {
        h = 60.0 * ((bf - rf) / d + 2.0);
    } else {
        h = 60.0 * ((rf - gf) / d + 4.0);
    }
}

static bool parse_hex_rgb(const std::string& raw, uint8_t& r, uint8_t& g, uint8_t& b) {
    std::string s;
    for (char c : raw) {
        if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')) s.push_back(c);
    }
    if (s.size() == 3) {
        std::string exp;
        exp.push_back(s[0]); exp.push_back(s[0]);
        exp.push_back(s[1]); exp.push_back(s[1]);
        exp.push_back(s[2]); exp.push_back(s[2]);
        s = exp;
    }
    if (s.size() != 6) return false;
    unsigned int val = 0;
    if (sscanf_s(s.c_str(), "%x", &val) != 1) return false;
    r = (uint8_t)((val >> 16) & 0xFF);
    g = (uint8_t)((val >> 8) & 0xFF);
    b = (uint8_t)(val & 0xFF);
    return true;
}

static std::string format_hex(uint8_t r, uint8_t g, uint8_t b) {
    char buf[16];
    snprintf(buf, sizeof(buf), "#%02x%02x%02x", (unsigned)r, (unsigned)g, (unsigned)b);
    return buf;
}

static void add_round_rect(Gdiplus::GraphicsPath& path, float x, float y, float w, float h, float rad) {
    float d = rad * 2.0f;
    if (d > w) d = w;
    if (d > h) d = h;
    path.AddArc(x, y, d, d, 180.0f, 90.0f);
    path.AddArc(x + w - d, y, d, d, 270.0f, 90.0f);
    path.AddArc(x + w - d, y + h - d, d, d, 0.0f, 90.0f);
    path.AddArc(x, y + h - d, d, d, 90.0f, 90.0f);
    path.CloseFigure();
}

enum {
    IDC_COLOR_HEX_EDIT = 4001
};

struct ColorPickerState {
    double h = 25.0;
    double s = 0.90;
    double v = 0.98;
    bool is_en = false;
    bool accepted = false;
    bool syncing_edit = false;
    int drag_mode = 0; // 0=none, 1=spectrum, 2=brightness
    int hover_btn = 0; // 0=none, 1=cancel, 2=apply
    bool tracking_mouse = false;
    int dpi = 96;
    HWND hwnd = nullptr;
    HWND hex_edit = nullptr;
    HFONT edit_font = nullptr;
    HBRUSH edit_bg = nullptr;
    Gdiplus::Bitmap* spectrum_bmp = nullptr;

    // 依 DPI 縮放座標，高解析度螢幕也能超清晰喔
    int sc(int px) const { return (px * dpi + 48) / 96; }

    RECT rect_spectrum() const { return { sc(20), sc(52), sc(306), sc(284) }; }
    RECT rect_preview()  const { return { sc(320), sc(52), sc(368), sc(284) }; }
    RECT rect_valbar()   const { return { sc(384), sc(52), sc(402), sc(284) }; }
    RECT rect_valhit()   const { return { sc(372), sc(44), sc(414), sc(292) }; }
    RECT rect_cancel()   const { return { sc(222), sc(338), sc(308), sc(370) }; }
    RECT rect_apply()    const { return { sc(318), sc(338), sc(404), sc(370) }; }

    void rebuild_spectrum() {
        delete spectrum_bmp;
        spectrum_bmp = nullptr;
        RECT rc = rect_spectrum();
        int w = rc.right - rc.left;
        int h_px = rc.bottom - rc.top;
        if (w <= 2 || h_px <= 2) return;
        spectrum_bmp = new Gdiplus::Bitmap(w, h_px, PixelFormat32bppARGB);
        Gdiplus::Rect lock_rc(0, 0, w, h_px);
        Gdiplus::BitmapData bd = {};
        if (spectrum_bmp->LockBits(&lock_rc, Gdiplus::ImageLockModeWrite, PixelFormat32bppARGB, &bd) == Gdiplus::Ok) {
            for (int y = 0; y < h_px; y++) {
                double sat = 1.0 - (double)y / (double)(h_px - 1);
                uint32_t* row = reinterpret_cast<uint32_t*>(static_cast<uint8_t*>(bd.Scan0) + y * bd.Stride);
                for (int x = 0; x < w; x++) {
                    double hue = (double)x / (double)(w - 1) * 360.0;
                    uint8_t r, g, b;
                    hsv_to_rgb(hue, sat, 1.0, r, g, b);
                    row[x] = 0xFF000000u | ((uint32_t)r << 16) | ((uint32_t)g << 8) | (uint32_t)b;
                }
            }
            spectrum_bmp->UnlockBits(&bd);
        }
    }

    void push_live_color() {
        uint8_t r, g, b;
        hsv_to_rgb(h, s, v, r, g, b);
        std::string hex = format_hex(r, g, b);
        std::lock_guard<std::mutex> lk(g_color_mu);
        if (g_color_live_hex != hex) {
            g_color_live_hex = hex;
            g_color_dirty = true;
        }
    }

    void sync_edit_text() {
        if (!hex_edit) return;
        uint8_t r, g, b;
        hsv_to_rgb(h, s, v, r, g, b);
        WCHAR wbuf[16];
        swprintf_s(wbuf, L"#%02X%02X%02X", (unsigned)r, (unsigned)g, (unsigned)b);
        syncing_edit = true;
        SetWindowTextW(hex_edit, wbuf);
        syncing_edit = false;
    }

    // 按 Enter 或點擊「套用」時補解析 3 碼（如 #f90）或 6 碼色碼，不會漏掉開拓者打好的字喔！
    void commit_edit_text() {
        if (!hex_edit) return;
        WCHAR wbuf[32] = {};
        GetWindowTextW(hex_edit, wbuf, 31);
        std::string u8 = wide_to_utf8(wbuf);
        uint8_t r = 0, g = 0, b = 0;
        if (parse_hex_rgb(u8, r, g, b)) {
            rgb_to_hsv(r, g, b, h, s, v);
        }
    }

    void update_from_spectrum(int mx, int my) {
        RECT rc = rect_spectrum();
        int rw = rc.right - rc.left - 1; if (rw < 1) rw = 1;
        int rh = rc.bottom - rc.top - 1; if (rh < 1) rh = 1;
        double nx = clamp_d((double)(mx - rc.left) / (double)rw, 0.0, 1.0);
        double ny = clamp_d((double)(my - rc.top) / (double)rh, 0.0, 1.0);
        h = nx * 359.99;
        s = 1.0 - ny;
        // 若原本停在純黑，點選光譜時自動把明度拉亮方便直覺選色喔
        if (v < 0.02) v = 0.90;
        sync_edit_text();
        push_live_color();
        InvalidateRect(hwnd, nullptr, FALSE);
    }

    void update_from_valbar(int my) {
        RECT rc = rect_valbar();
        int rh = rc.bottom - rc.top - 1; if (rh < 1) rh = 1;
        double ny = clamp_d((double)(my - rc.top) / (double)rh, 0.0, 1.0);
        v = 1.0 - ny;
        sync_edit_text();
        push_live_color();
        InvalidateRect(hwnd, nullptr, FALSE);
    }

    void paint(HDC hdc) {
        RECT cli = {};
        GetClientRect(hwnd, &cli);
        int cw = cli.right - cli.left;
        int ch = cli.bottom - cli.top;
        if (cw <= 0 || ch <= 0) return;

        // 離屏雙緩衝繪製，拖曳彩虹調色盤與亮度條 100% 零閃爍喔！
        HDC memdc = CreateCompatibleDC(hdc);
        if (!memdc) return;
        HBITMAP membmp = CreateCompatibleBitmap(hdc, cw, ch);
        if (!membmp) { DeleteDC(memdc); return; }
        HGDIOBJ oldbmp = SelectObject(memdc, membmp);

        {
            Gdiplus::Graphics g(memdc);
            g.SetSmoothingMode(Gdiplus::SmoothingModeAntiAlias);
            g.SetTextRenderingHint(Gdiplus::TextRenderingHintClearTypeGridFit);

            // 深色卡片底色（貼合 Discord 暗色介面）
            Gdiplus::SolidBrush bg_br(Gdiplus::Color(255, 30, 31, 34));
            g.FillRectangle(&bg_br, 0, 0, cw, ch);

            // 標題「編輯色彩」（三重字型兜底，任何精簡版 Windows 都不會缺字閃退喔）
            Gdiplus::FontFamily ff(L"Microsoft JhengHei UI");
            Gdiplus::FontFamily ff_fb(L"Segoe UI");
            const Gdiplus::FontFamily* use_ff =
                (ff.GetLastStatus() == Gdiplus::Ok) ? &ff :
                ((ff_fb.GetLastStatus() == Gdiplus::Ok) ? &ff_fb : Gdiplus::FontFamily::GenericSansSerif());
            Gdiplus::Font title_font(use_ff, (Gdiplus::REAL)sc(17), Gdiplus::FontStyleBold, Gdiplus::UnitPixel);
            Gdiplus::Font label_font(use_ff, (Gdiplus::REAL)sc(13), Gdiplus::FontStyleRegular, Gdiplus::UnitPixel);
            Gdiplus::Font btn_font(use_ff, (Gdiplus::REAL)sc(13), Gdiplus::FontStyleBold, Gdiplus::UnitPixel);
            Gdiplus::SolidBrush txt_br(Gdiplus::Color(255, 242, 243, 245));
            Gdiplus::SolidBrush muted_br(Gdiplus::Color(255, 181, 186, 193));

            const WCHAR* title_txt = is_en ? L"Edit Colors" : L"\u7DE8\u8F2F\u8272\u5F69";
            g.DrawString(title_txt, -1, &title_font, Gdiplus::PointF((float)sc(18), (float)sc(14)), &txt_br);

            uint8_t cr = 0, cg = 0, cb = 0;
            hsv_to_rgb(h, s, v, cr, cg, cb);
            uint8_t tr = 0, tg = 0, tb = 0;
            hsv_to_rgb(h, s, 1.0, tr, tg, tb);

            // 1. 左側：2D 全彩彩虹光譜方框（圓角裁切＋高對比圓環準心）
            RECT rspec = rect_spectrum();
            {
                Gdiplus::GraphicsPath clip_path;
                add_round_rect(clip_path, (float)rspec.left, (float)rspec.top,
                               (float)(rspec.right - rspec.left), (float)(rspec.bottom - rspec.top), (float)sc(8));
                Gdiplus::GraphicsState st = g.Save();
                g.SetClip(&clip_path);
                if (spectrum_bmp) {
                    g.DrawImage(spectrum_bmp, rspec.left, rspec.top,
                                rspec.right - rspec.left, rspec.bottom - rspec.top);
                }
                // 選取準心（外白內黑雙環，任何顏色上都清楚喔）
                float cx = (float)rspec.left + (float)((h / 360.0) * (rspec.right - rspec.left - 1));
                float cy = (float)rspec.top + (float)((1.0 - s) * (rspec.bottom - rspec.top - 1));
                float rad = (float)sc(7);
                Gdiplus::Pen outer_pen(Gdiplus::Color(255, 255, 255, 255), (float)sc(3));
                Gdiplus::Pen inner_pen(Gdiplus::Color(255, 18, 19, 22), (float)sc(2));
                g.DrawEllipse(&outer_pen, cx - rad, cy - rad, rad * 2.0f, rad * 2.0f);
                g.DrawEllipse(&inner_pen, cx - rad + 1.0f, cy - rad + 1.0f, (rad - 1.0f) * 2.0f, (rad - 1.0f) * 2.0f);
                g.Restore(st);

                Gdiplus::Pen border_pen(Gdiplus::Color(255, 78, 80, 88), 1.0f);
                g.DrawPath(&border_pen, &clip_path);
            }

            // 2. 中間：直立圓角即時預覽色塊
            RECT rprev = rect_preview();
            {
                Gdiplus::GraphicsPath ppath;
                add_round_rect(ppath, (float)rprev.left, (float)rprev.top,
                               (float)(rprev.right - rprev.left), (float)(rprev.bottom - rprev.top), (float)sc(8));
                Gdiplus::SolidBrush prev_br(Gdiplus::Color(255, cr, cg, cb));
                g.FillPath(&prev_br, &ppath);
                Gdiplus::Pen border_pen(Gdiplus::Color(255, 92, 95, 104), 1.0f);
                g.DrawPath(&border_pen, &ppath);
            }

            // 3. 右側：直立明暗度滑桿（上方為當前最亮色／純白 → 下方為純黑）
            RECT rval = rect_valbar();
            {
                Gdiplus::GraphicsPath vpath;
                add_round_rect(vpath, (float)rval.left, (float)rval.top,
                               (float)(rval.right - rval.left), (float)(rval.bottom - rval.top), (float)sc(8));
                Gdiplus::LinearGradientBrush vgrad(
                    Gdiplus::Point(rval.left, rval.top),
                    Gdiplus::Point(rval.left, rval.bottom),
                    Gdiplus::Color(255, tr, tg, tb),
                    Gdiplus::Color(255, 0, 0, 0));
                vgrad.SetWrapMode(Gdiplus::WrapModeTileFlipXY);
                g.FillPath(&vgrad, &vpath);
                Gdiplus::Pen border_pen(Gdiplus::Color(255, 78, 80, 88), 1.0f);
                g.DrawPath(&border_pen, &vpath);

                // 圓形拖曳把手
                float tx = (float)(rval.left + rval.right) * 0.5f;
                float ty = (float)rval.top + (float)((1.0 - v) * (rval.bottom - rval.top - 1));
                float trad = (float)sc(10);
                Gdiplus::SolidBrush sh_br(Gdiplus::Color(110, 0, 0, 0));
                g.FillEllipse(&sh_br, tx - trad - 1.0f, ty - trad + 1.0f, (trad + 1.0f) * 2.0f, (trad + 1.0f) * 2.0f);
                Gdiplus::SolidBrush ring_br(Gdiplus::Color(255, 245, 246, 248));
                g.FillEllipse(&ring_br, tx - trad, ty - trad, trad * 2.0f, trad * 2.0f);
                float irad = (float)sc(6);
                Gdiplus::SolidBrush dot_br(Gdiplus::Color(255, cr, cg, cb));
                g.FillEllipse(&dot_br, tx - irad, ty - irad, irad * 2.0f, irad * 2.0f);
            }

            // 4. 下方色碼列（HEX 標籤 + 輸入框邊框 + 即時 RGB 數值）
            g.DrawString(L"HEX", -1, &label_font, Gdiplus::PointF((float)sc(20), (float)sc(303)), &muted_br);
            {
                Gdiplus::GraphicsPath epath;
                add_round_rect(epath, (float)sc(54), (float)sc(297), (float)sc(100), (float)sc(28), (float)sc(6));
                Gdiplus::SolidBrush ebg(Gdiplus::Color(255, 17, 18, 20));
                Gdiplus::Pen epen(Gdiplus::Color(255, 78, 80, 88), 1.0f);
                g.FillPath(&ebg, &epath);
                g.DrawPath(&epen, &epath);
            }
            WCHAR rgb_buf[48];
            swprintf_s(rgb_buf, L"RGB(%u, %u, %u)", (unsigned)cr, (unsigned)cg, (unsigned)cb);
            g.DrawString(rgb_buf, -1, &label_font, Gdiplus::PointF((float)sc(168), (float)sc(303)), &muted_br);

            // 5. 底部按鈕：「取消」與「套用」（圓角現代按鈕，無老舊 Win95 灰框）
            auto draw_btn = [&](const RECT& rc, const WCHAR* text, Gdiplus::Color fill) {
                Gdiplus::GraphicsPath bp;
                add_round_rect(bp, (float)rc.left, (float)rc.top,
                               (float)(rc.right - rc.left), (float)(rc.bottom - rc.top), (float)sc(7));
                Gdiplus::SolidBrush br(fill);
                g.FillPath(&br, &bp);
                Gdiplus::StringFormat sf;
                sf.SetAlignment(Gdiplus::StringAlignmentCenter);
                sf.SetLineAlignment(Gdiplus::StringAlignmentCenter);
                Gdiplus::RectF rf((float)rc.left, (float)rc.top,
                                  (float)(rc.right - rc.left), (float)(rc.bottom - rc.top));
                g.DrawString(text, -1, &btn_font, rf, &sf, &txt_br);
            };
            draw_btn(rect_cancel(), is_en ? L"Cancel" : L"\u53D6\u6D88",
                     hover_btn == 1 ? Gdiplus::Color(255, 78, 80, 88) : Gdiplus::Color(255, 56, 58, 64));
            draw_btn(rect_apply(), is_en ? L"Apply" : L"\u5957\u7528",
                     hover_btn == 2 ? Gdiplus::Color(255, 71, 82, 196) : Gdiplus::Color(255, 88, 101, 242));
        }

        BitBlt(hdc, 0, 0, cw, ch, memdc, 0, 0, SRCCOPY);
        SelectObject(memdc, oldbmp);
        DeleteObject(membmp);
        DeleteDC(memdc);
    }
};

static bool pt_in_rect(const RECT& r, int x, int y) {
    return x >= r.left && x <= r.right && y >= r.top && y <= r.bottom;
}

static LRESULT CALLBACK color_picker_wndproc(HWND hwnd, UINT msg, WPARAM wp, LPARAM lp) {
    auto* st = reinterpret_cast<ColorPickerState*>(GetWindowLongPtrW(hwnd, GWLP_USERDATA));
    switch (msg) {
        case WM_NCCREATE: {
            auto* cs = reinterpret_cast<CREATESTRUCTW*>(lp);
            SetWindowLongPtrW(hwnd, GWLP_USERDATA, reinterpret_cast<LONG_PTR>(cs->lpCreateParams));
            return DefWindowProcW(hwnd, msg, wp, lp);
        }
        case WM_CREATE: {
            if (!st) return -1;
            st->hwnd = hwnd;
            // 啟用 Win10/11 深色標題列與圓角視窗（動態載入 dwmapi，舊版系統也能安全執行）
            HMODULE dwm = LoadLibraryW(L"dwmapi.dll");
            if (dwm) {
                typedef HRESULT(WINAPI* DwmSetAttrFn)(HWND, DWORD, LPCVOID, DWORD);
                auto fn = reinterpret_cast<DwmSetAttrFn>(GetProcAddress(dwm, "DwmSetWindowAttribute"));
                if (fn) {
                    BOOL dark = TRUE;
                    fn(hwnd, 20, &dark, sizeof(dark)); // DWMWA_USE_IMMERSIVE_DARK_MODE
                    DWORD corner = 2;                  // DWMWCP_ROUND
                    fn(hwnd, 33, &corner, sizeof(corner));
                }
                FreeLibrary(dwm);
            }
            st->rebuild_spectrum();
            st->edit_bg = CreateSolidBrush(RGB(17, 18, 20));
            st->edit_font = CreateFontW(
                -st->sc(14), 0, 0, 0, FW_SEMIBOLD, FALSE, FALSE, FALSE,
                DEFAULT_CHARSET, OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS, CLEARTYPE_QUALITY,
                FIXED_PITCH | FF_MODERN, L"Consolas");
            st->hex_edit = CreateWindowExW(
                0, L"EDIT", L"#F97316",
                WS_CHILD | WS_VISIBLE | ES_LEFT | ES_AUTOHSCROLL,
                st->sc(62), st->sc(303), st->sc(84), st->sc(18),
                hwnd, reinterpret_cast<HMENU>((INT_PTR)IDC_COLOR_HEX_EDIT), nullptr, nullptr);
            if (st->hex_edit) {
                SendMessageW(st->hex_edit, WM_SETFONT, reinterpret_cast<WPARAM>(st->edit_font), TRUE);
                SendMessageW(st->hex_edit, EM_SETLIMITTEXT, 9, 0);
                st->sync_edit_text();
            }
            return 0;
        }
        case WM_ERASEBKGND:
            return 1;
        case WM_CTLCOLOREDIT: {
            if (st && st->edit_bg) {
                HDC hdc = reinterpret_cast<HDC>(wp);
                SetTextColor(hdc, RGB(242, 243, 245));
                SetBkColor(hdc, RGB(17, 18, 20));
                return reinterpret_cast<LRESULT>(st->edit_bg);
            }
            break;
        }
        case WM_COMMAND: {
            if (st && LOWORD(wp) == IDC_COLOR_HEX_EDIT && HIWORD(wp) == EN_CHANGE && !st->syncing_edit) {
                WCHAR wbuf[32] = {};
                GetWindowTextW(st->hex_edit, wbuf, 31);
                std::string u8 = wide_to_utf8(wbuf);
                // 僅在輸入完整 6 碼色碼時同步準心與即時套色，避免打字過程干擾游標喔
                int hex_digits = 0;
                for (char c : u8) {
                    if ((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F')) hex_digits++;
                }
                uint8_t r, g, b;
                if (hex_digits == 6 && parse_hex_rgb(u8, r, g, b)) {
                    rgb_to_hsv(r, g, b, st->h, st->s, st->v);
                    st->push_live_color();
                    InvalidateRect(hwnd, nullptr, FALSE);
                }
            }
            return 0;
        }
        case WM_LBUTTONDOWN: {
            if (!st) break;
            int x = (int)(short)LOWORD(lp);
            int y = (int)(short)HIWORD(lp);
            if (pt_in_rect(st->rect_spectrum(), x, y)) {
                SetFocus(hwnd);
                st->drag_mode = 1;
                SetCapture(hwnd);
                st->update_from_spectrum(x, y);
            } else if (pt_in_rect(st->rect_valhit(), x, y)) {
                SetFocus(hwnd);
                st->drag_mode = 2;
                SetCapture(hwnd);
                st->update_from_valbar(y);
            } else if (pt_in_rect(st->rect_apply(), x, y)) {
                st->commit_edit_text();
                st->accepted = true;
                DestroyWindow(hwnd);
            } else if (pt_in_rect(st->rect_cancel(), x, y)) {
                st->accepted = false;
                DestroyWindow(hwnd);
            }
            return 0;
        }
        case WM_MOUSEMOVE: {
            if (!st) break;
            int x = (int)(short)LOWORD(lp);
            int y = (int)(short)HIWORD(lp);
            if (!st->tracking_mouse) {
                TRACKMOUSEEVENT tme = { sizeof(tme), TME_LEAVE, hwnd, 0 };
                TrackMouseEvent(&tme);
                st->tracking_mouse = true;
            }
            if (st->drag_mode == 1) {
                st->update_from_spectrum(x, y);
            } else if (st->drag_mode == 2) {
                st->update_from_valbar(y);
            } else {
                int nh = pt_in_rect(st->rect_cancel(), x, y) ? 1 : (pt_in_rect(st->rect_apply(), x, y) ? 2 : 0);
                if (nh != st->hover_btn) {
                    st->hover_btn = nh;
                    InvalidateRect(hwnd, nullptr, FALSE);
                }
            }
            return 0;
        }
        case WM_MOUSELEAVE: {
            if (st) {
                st->tracking_mouse = false;
                if (st->hover_btn != 0) {
                    st->hover_btn = 0;
                    InvalidateRect(hwnd, nullptr, FALSE);
                }
            }
            return 0;
        }
        case WM_LBUTTONUP: {
            if (st && st->drag_mode != 0) {
                st->drag_mode = 0;
                ReleaseCapture();
            }
            return 0;
        }
        case WM_CAPTURECHANGED: {
            if (st) st->drag_mode = 0;
            return 0;
        }
        case WM_KEYDOWN: {
            if (st) {
                if (wp == VK_ESCAPE) {
                    st->accepted = false;
                    DestroyWindow(hwnd);
                    return 0;
                }
                if (wp == VK_RETURN) {
                    st->commit_edit_text();
                    st->accepted = true;
                    DestroyWindow(hwnd);
                    return 0;
                }
            }
            break;
        }
        case WM_PAINT: {
            PAINTSTRUCT ps = {};
            HDC hdc = BeginPaint(hwnd, &ps);
            if (st) st->paint(hdc);
            EndPaint(hwnd, &ps);
            return 0;
        }
        case WM_CLOSE: {
            if (st) st->accepted = false;
            DestroyWindow(hwnd);
            return 0;
        }
        case WM_DESTROY: {
            g_color_hwnd.store(nullptr, std::memory_order_release);
            if (st) {
                delete st->spectrum_bmp;
                st->spectrum_bmp = nullptr;
                if (st->edit_font) { DeleteObject(st->edit_font); st->edit_font = nullptr; }
                if (st->edit_bg) { DeleteObject(st->edit_bg); st->edit_bg = nullptr; }
            }
            PostQuitMessage(0);
            return 0;
        }
    }
    return DefWindowProcW(hwnd, msg, wp, lp);
}

static DWORD WINAPI color_picker_worker(LPVOID param) {
    HMODULE self_mod = nullptr;
    {
        PickArgs* pa = static_cast<PickArgs*>(param);
        std::string opts = pa ? pa->json : "";
        self_mod = pa ? pa->self_mod : nullptr;
        delete pa;

        Gdiplus::GdiplusStartupInput gdipIn;
        ULONG_PTR gdipToken = 0;
        bool gdipOk = (Gdiplus::GdiplusStartup(&gdipToken, &gdipIn, nullptr) == Gdiplus::Ok);

        std::string result = "CANCEL";
        do {
            if (!gdipOk || g_unloading.load(std::memory_order_acquire)) {
                result = gdipOk ? "CANCEL" : "ERR:GdiplusStartup failed";
                break;
            }
            ColorPickerState st;
            st.is_en = (json_get_str(opts, "lang", "zh") == "en");
            std::string init_hex = sanitize_hex(json_get_str(opts, "hex", "#f97316"));
            uint8_t ir = 249, ig = 115, ib = 22;
            if (parse_hex_rgb(init_hex, ir, ig, ib)) {
                rgb_to_hsv(ir, ig, ib, st.h, st.s, st.v);
            }

            // 取得本 DLL 模組代號並註冊視窗類別
            HMODULE hmod = nullptr;
            GetModuleHandleExW(
                GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
                reinterpret_cast<LPCWSTR>(&color_picker_wndproc), &hmod);
            const WCHAR* cls_name = L"EmberColorPicker2DWnd";
            WNDCLASSEXW wc = {};
            wc.cbSize = sizeof(wc);
            wc.style = CS_HREDRAW | CS_VREDRAW;
            wc.lpfnWndProc = color_picker_wndproc;
            wc.hInstance = hmod;
            wc.hCursor = LoadCursorW(nullptr, MAKEINTRESOURCEW(32512)); // IDC_ARROW (Unicode)
            wc.lpszClassName = cls_name;
            RegisterClassExW(&wc);

            // 偵測滑鼠所在螢幕的實際 DPI（多螢幕混用不同縮放也能精準對齊喔！）
            POINT cur_pt = {};
            GetCursorPos(&cur_pt);
            HMONITOR hmon = MonitorFromPoint(cur_pt, MONITOR_DEFAULTTONEAREST);
            MONITORINFO mi = { sizeof(mi) };
            GetMonitorInfoW(hmon, &mi);
            bool got_mon_dpi = false;
            HMODULE shcore = LoadLibraryW(L"shcore.dll");
            if (shcore) {
                typedef HRESULT(WINAPI* GetDpiForMonitorFn)(HMONITOR, int, UINT*, UINT*);
                auto fn = reinterpret_cast<GetDpiForMonitorFn>(GetProcAddress(shcore, "GetDpiForMonitor"));
                UINT dx = 0, dy = 0;
                if (fn && SUCCEEDED(fn(hmon, 0, &dx, &dy)) && dx >= 96 && dx <= 384) {
                    st.dpi = (int)dx;
                    got_mon_dpi = true;
                }
                FreeLibrary(shcore);
            }
            if (!got_mon_dpi) {
                HDC screen_dc = GetDC(nullptr);
                if (screen_dc) {
                    int log_dpi = GetDeviceCaps(screen_dc, LOGPIXELSX);
                    if (log_dpi >= 96 && log_dpi <= 384) st.dpi = log_dpi;
                    ReleaseDC(nullptr, screen_dc);
                }
            }

            DWORD style = WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_CLIPCHILDREN;
            DWORD ex_style = WS_EX_TOPMOST | WS_EX_TOOLWINDOW;
            RECT wr = { 0, 0, st.sc(424), st.sc(386) };
            AdjustWindowRectEx(&wr, style, FALSE, ex_style);
            int ww = wr.right - wr.left;
            int wh = wr.bottom - wr.top;
            int wx = (mi.rcWork.left + mi.rcWork.right - ww) / 2;
            int wy = (mi.rcWork.top + mi.rcWork.bottom - wh) / 2;

            const WCHAR* wnd_title = st.is_en ? L"Ember - Edit Colors" : L"Ember - \u7DE8\u8F2F\u8272\u5F69";
            HWND hwnd = CreateWindowExW(
                ex_style, cls_name, wnd_title, style,
                wx, wy, ww, wh, nullptr, nullptr, hmod, &st);
            if (!hwnd) {
                result = "ERR:CreateWindowExW failed";
                break;
            }
            if (g_unloading.load(std::memory_order_acquire)) {
                DestroyWindow(hwnd);
                result = "CANCEL";
                break;
            }
            g_color_hwnd.store(hwnd, std::memory_order_release);
            ShowWindow(hwnd, SW_SHOW);
            SetForegroundWindow(hwnd);
            UpdateWindow(hwnd);

            MSG msg = {};
            while (GetMessageW(&msg, nullptr, 0, 0) > 0) {
                if (g_unloading.load(std::memory_order_acquire)) {
                    DestroyWindow(hwnd);
                    break;
                }
                // 在色碼輸入框按 Enter / Esc 也能直接套用或取消喔！
                if (msg.message == WM_KEYDOWN && (msg.wParam == VK_RETURN || msg.wParam == VK_ESCAPE)) {
                    SendMessageW(hwnd, WM_KEYDOWN, msg.wParam, msg.lParam);
                    continue;
                }
                TranslateMessage(&msg);
                DispatchMessageW(&msg);
            }

            if (st.accepted) {
                uint8_t fr, fg, fb;
                hsv_to_rgb(st.h, st.s, st.v, fr, fg, fb);
                result = "DONE:" + format_hex(fr, fg, fb);
            } else {
                result = "CANCEL";
            }
        } while (false);

        g_color_hwnd.store(nullptr, std::memory_order_release);
        if (gdipToken) Gdiplus::GdiplusShutdown(gdipToken);

        {
            std::lock_guard<std::mutex> lk(g_color_mu);
            g_color_status = result;
            g_color_dirty = false;
        }
        g_color_picking.store(false, std::memory_order_release);
    }
    if (self_mod) FreeLibraryAndExitThread(self_mod, 0);
    return 0;
}

extern "C" {

__declspec(dllexport) int32_t sunbird_native_init(const SunbirdApi* api) {
    if (!api || api->version != 1 || !api->query) return -1;
    std::string home;
    if (api->query(api->context, reinterpret_cast<const uint8_t*>("home"), 4, home_reply_cb, &home) != 0 || home.empty()) {
        return -2;
    }
    g_unloading.store(false, std::memory_order_release);
    std::lock_guard<std::mutex> lk(g_mu);
    g_home_utf8 = home;
    g_status = "IDLE";
    return 0;
}

__declspec(dllexport) void sunbird_native_unload() {
    g_unloading.store(true, std::memory_order_release);
    HWND cw = g_color_hwnd.load(std::memory_order_acquire);
    if (cw && IsWindow(cw)) {
        PostMessageW(cw, WM_CLOSE, 0, 0);
    }
    HANDLE join_th = nullptr;
    {
        std::lock_guard<std::mutex> lk(g_color_mu);
        join_th = g_color_thread;
        g_color_thread = nullptr;
        g_color_status = "IDLE";
        g_color_dirty = false;
    }
    if (join_th) {
        WaitForSingleObject(join_th, 1500);
        CloseHandle(join_th);
    }
    {
        std::lock_guard<std::mutex> lk(g_mu);
        g_status = "IDLE";
    }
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
    pa->self_mod = hold_self_module();
    HANDLE th = CreateThread(nullptr, 0, pick_worker, pa, 0, nullptr);
    if (!th) {
        if (pa->self_mod) FreeLibrary(pa->self_mod);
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

__declspec(dllexport) void start_pick_color(const uint8_t* arg, size_t len, SunbirdReply reply, void* slot) {
    bool expected = false;
    if (!g_color_picking.compare_exchange_strong(expected, true)) {
        HWND cw = g_color_hwnd.load(std::memory_order_acquire);
        if (cw && IsWindow(cw)) {
            ShowWindow(cw, SW_RESTORE);
            SetForegroundWindow(cw);
        }
        const char* busy = "BUSY";
        if (reply) reply(slot, reinterpret_cast<const uint8_t*>(busy), 4);
        return;
    }
    HANDLE prev_th = nullptr;
    {
        std::lock_guard<std::mutex> lk(g_color_mu);
        prev_th = g_color_thread;
        g_color_thread = nullptr;
        g_color_status = "PENDING";
        g_color_live_hex.clear();
        g_color_dirty = false;
    }
    if (prev_th) CloseHandle(prev_th);
    auto* pa = new PickArgs();
    if (arg && len > 0) pa->json.assign(reinterpret_cast<const char*>(arg), len);
    pa->self_mod = hold_self_module();
    HANDLE th = CreateThread(nullptr, 0, color_picker_worker, pa, 0, nullptr);
    if (!th) {
        if (pa->self_mod) FreeLibrary(pa->self_mod);
        delete pa;
        g_color_picking.store(false, std::memory_order_release);
        const char* err = "ERR:CreateThread failed";
        if (reply) reply(slot, reinterpret_cast<const uint8_t*>(err), strlen(err));
        return;
    }
    {
        std::lock_guard<std::mutex> lk(g_color_mu);
        g_color_thread = th;
    }
    const char* ok = "STARTED";
    if (reply) reply(slot, reinterpret_cast<const uint8_t*>(ok), 7);
}

__declspec(dllexport) void poll_pick_color(const uint8_t*, size_t, SunbirdReply reply, void* slot) {
    std::string out;
    {
        std::lock_guard<std::mutex> lk(g_color_mu);
        if (g_color_status == "PENDING") {
            if (g_color_dirty && !g_color_live_hex.empty()) {
                g_color_dirty = false;
                out = "LIVE:" + g_color_live_hex;
            } else {
                out = "PENDING";
            }
        } else {
            out = g_color_status;
            if (g_color_status != "IDLE") {
                g_color_status = "IDLE";
                g_color_dirty = false;
            }
        }
    }
    if (reply) reply(slot, reinterpret_cast<const uint8_t*>(out.data()), out.size());
}

} // extern "C"
