// @description {{DESC:Ember 內建背景圖片上傳與外觀調色盤：在 Discord 內直接上傳本機背景圖片（PNG/JPG/BMP）、調色盤、背景暗度與頻道框體（/bg、/wallpaper）|Ember Appearance: in-Discord wallpaper image uploader, color palette, dimness & UI box opacity (/bg, /wallpaper)}}
// @version 2.3.12
// @author Ember
// @permissions native

const EMBER_LANG = "{{LANG}}";
const IS_EN = EMBER_LANG === "en";

const WALLPAPER_DLL_URL =
  "https://github.com/webo9804/Ember/releases/download/v2.3.12/ember-wallpaper-windows-x86_64.dll";
const WALLPAPER_DLL_SHA256 =
  "7aba22b530ac5e29800a034cb74a0e2d28db9ab89a33cb06ac6e3c8a1c788fcf";

const STORAGE_LOOK_KEY = "noWallpaperLook";

const T = IS_EN
  ? {
      panelTitle: "Ember Appearance",
      badgePrefix: "Color ",
      headerBtnLabel: "Ember Wallpaper & Colors",
      btnPickWallpaper: "Upload Background Image / Theme...",
      btnPicking: "Waiting for file dialog...",
      secThemeTitle: "Active Background",
      optNone: "Default Discord",
      secPaletteTitle: "Quick Color Swatches",
      secHslTitle: "HSL Fine-Tuning",
      btnModeWheel: "2D Color Picker",
      btnModeWheelOpen: "Color Picker Open...",
      btnModeHsl: "HSL Sliders",
      hexFieldTitle: "Color Code (#RRGGBB, #RGB, or R,G,B)",
      btnApplyColor: "Apply Color Code",
      toastBadColor: "Enter a valid color like #f97316, #f90, or 249,115,22",
      tipNativePicker: "Tip: Click '2D Color Picker' for the full rainbow spectrum box + brightness bar.",
      hueLabel: "Hue",
      satLabel: "Saturation",
      litLabel: "Lightness",
      secDimTitle: "Background Dim",
      secPanelTitle: "Channel & UI Box Opacity",
      secGlowTitle: "Edge Glow",
      secTintTitle: "Color Tint",
      btnReset: "Reset",
      btnClear: "Clear",
      btnFolder: "Themes Folder",
      toastAppliedColor: "Color: ",
      toastCleared: "Restored default appearance.",
      toastReset: "Reset to defaults.",
      toastNoTheme: "Pick a background image first.",
      toastThemeOn: "Theme: ",
      toastWallpaperApplied: "Background updated: ",
      toastNativeNeeded:
        "Please click 'Allow Native Code' in the popup. If you dismissed or don't see it, restart Discord (or click Reload All in Settings) and click Upload Background again. (/bg HSL sliders and Ember.exe Upload work without this permission.)",
      toastLoadingPicker: "Preparing image picker...",
      toastPickBusy: "File dialog is already open.",
      toastPickFailed: "Could not apply background: ",
      cmdBgDesc: "Open Ember Appearance panel (wallpaper, colors, boxes)",
      cmdWallDesc: "Upload a background image or .theme.css directly inside Discord",
      setPickTitle: "Upload Background Image / Theme...",
      setPickDesc: "Upload a PNG/JPG/BMP wallpaper or .theme.css file right inside Discord",
      setColorWheelTitle: "Open 2D Rainbow Color Picker (Edit Colors)",
      setColorWheelDesc: "Full rainbow spectrum box + live color preview bar + brightness slider",
      setOpenTitle: "Open Floating Color Studio (HSL / /bg)",
      setOpenDesc: "Open draggable studio with 2D color picker, HSL sliders, swatches & box opacity",
      setAccountTitle: "Bottom-Left Quick Button",
      setAccountDesc: "Show palette button next to the Settings gear at the bottom-left",
      setHeaderTitle: "Top Bar Shortcut",
      setHeaderDesc: "Show palette button in the top toolbar",
      setAccentTitle: "Accent Color (2D Color Picker)",
      setAccentDesc: "Full 2D color wheel (syncs live and persists across restarts)",
      setColorCodeTitle: "Color Code (#RRGGBB, #RGB, or R,G,B)",
      setColorCodeDesc: "Type any hex or RGB code (e.g. #f97316 or 249,115,22) to apply live",
      setDimTitle: "Background Dim (%)",
      setPanelTitle: "Channel & UI Box Opacity (%)",
      setGlowTitle: "Edge Glow (%)",
      setTintTitle: "Color Tint (%)",
      setClearTitle: "Clear Background",
      setResetTitle: "Reset Values",
      setFolderTitle: "Open Themes Folder",
      swatches: [
        { name: "Ember", hex: "#f97316" },
        { name: "Cyan", hex: "#50c8cd" },
        { name: "Sakura", hex: "#f472b6" },
        { name: "Lavender", hex: "#a78bfa" },
        { name: "Sky", hex: "#60a5fa" },
        { name: "Emerald", hex: "#34d399" },
        { name: "Amber", hex: "#fbbf24" },
        { name: "Coral", hex: "#fb7185" },
        { name: "Crimson", hex: "#ef4444" },
        { name: "Indigo", hex: "#818cf8" },
        { name: "Mint", hex: "#2dd4bf" },
        { name: "Pearl", hex: "#e2e8f0" },
      ],
    }
  : {
      panelTitle: "Ember 外觀與背景",
      badgePrefix: "配色 ",
      headerBtnLabel: "Ember 外觀與背景",
      btnPickWallpaper: "上傳背景圖片 / 匯入主題…",
      btnPicking: "等待選擇檔案…",
      secThemeTitle: "背景主題",
      optNone: "原版外觀",
      secPaletteTitle: "常用快速配色",
      secHslTitle: "HSL 色相微調",
      btnModeWheel: "全彩調色盤",
      btnModeWheelOpen: "編輯色彩開啟中…",
      btnModeHsl: "HSL 調色盤",
      hexFieldTitle: "輸入顏色代碼（#RRGGBB、#RGB 或 R,G,B）",
      btnApplyColor: "套用色碼",
      toastBadColor: "請輸入正確色碼，例如 #f97316、#f90 或 249, 115, 22",
      tipNativePicker: "提示：點上方「全彩調色盤」即可開啟 2D 彩虹光譜方框＋明暗度滑桿，拖曳即時套色喔！",
      hueLabel: "色相",
      satLabel: "飽和度",
      litLabel: "明度",
      secDimTitle: "背景暗度",
      secPanelTitle: "頻道與介面框透明度",
      secGlowTitle: "邊緣微光",
      secTintTitle: "色調融合",
      btnReset: "重置",
      btnClear: "清除",
      btnFolder: "主題資料夾",
      toastAppliedColor: "已套用配色：",
      toastCleared: "已恢復原版外觀。",
      toastReset: "已重置數值。",
      toastNoTheme: "請先點「上傳背景圖片」套用一張背景。",
      toastThemeOn: "已切換：",
      toastWallpaperApplied: "已套用背景：",
      toastNativeNeeded:
        "請在彈出的「Allow Native Code」視窗點允許；若剛才按掉或沒看到，請重開 Discord（或到 Ember 設定點「全部重載」）後再點一次「上傳背景」喔！（/bg 的 HSL 滑桿與 Ember.exe「上傳圖片…」免此權限也能直接用）",
      toastLoadingPicker: "正在準備圖片上傳工具…",
      toastPickBusy: "選檔視窗已經開啟中。",
      toastPickFailed: "無法套用背景：",
      cmdBgDesc: "開啟 Ember 外觀與背景面板（上傳背景圖、調色盤、框體透明度）",
      cmdWallDesc: "在 Discord 內直接上傳背景圖片或匯入 .theme.css",
      setPickTitle: "上傳背景圖片 / 匯入主題…",
      setPickDesc: "直接在 Discord 內上傳 PNG／JPG／BMP 背景圖片或 .theme.css 主題檔",
      setColorWheelTitle: "開啟 2D 全彩調色盤（編輯色彩）",
      setColorWheelDesc: "開啟彩虹全彩光譜方框＋直立預覽色塊＋明暗度滑桿（拖曳即時預覽）",
      setOpenTitle: "開啟浮動調色面板（HSL／/bg）",
      setOpenDesc: "開啟可拖曳的浮動調色面板（全彩調色盤、HSL 滑桿、12 色快速切換與框體透明度）",
      setAccountTitle: "左下角個人列快捷鈕",
      setAccountDesc: "在左下角齒輪設定鈕旁顯示外觀調色盤快捷鈕",
      setHeaderTitle: "頂部工具列快捷鈕",
      setHeaderDesc: "在上方工具列顯示外觀按鈕",
      setAccentTitle: "主題配色（2D 全彩調色盤）",
      setAccentDesc: "原生 2D 調色盤（即時套用，重開 Discord 也會保留）",
      setColorCodeTitle: "輸入顏色代碼（#RRGGBB、#RGB 或 R,G,B）",
      setColorCodeDesc: "直接輸入色碼（如 #f97316、#f90 或 249,115,22）即刻套用",
      setDimTitle: "背景暗度（%）",
      setPanelTitle: "頻道與介面框透明度（%）",
      setGlowTitle: "邊緣微光（%）",
      setTintTitle: "色調融合（%）",
      setClearTitle: "清除背景（恢復原版）",
      setResetTitle: "重置數值",
      setFolderTitle: "開啟主題資料夾",
      swatches: [
        { name: "餘燼橘", hex: "#f97316" },
        { name: "青碧", hex: "#50c8cd" },
        { name: "櫻粉", hex: "#f472b6" },
        { name: "薰衣紫", hex: "#a78bfa" },
        { name: "星空藍", hex: "#60a5fa" },
        { name: "翡翠綠", hex: "#34d399" },
        { name: "琥珀金", hex: "#fbbf24" },
        { name: "珊瑚紅", hex: "#fb7185" },
        { name: "緋紅", hex: "#ef4444" },
        { name: "靛藍", hex: "#818cf8" },
        { name: "薄荷青", hex: "#2dd4bf" },
        { name: "珍珠白", hex: "#e2e8f0" },
      ],
    };

function clamp(v, lo, hi) {
  return Math.max(lo, Math.min(hi, v));
}

function normalizeHex(raw) {
  // 防呆支援數值色碼（0xRRGGBB）與各種字串格式喔
  if (typeof raw === "number" && Number.isFinite(raw)) {
    return "#" + ((Math.round(raw) >>> 0) & 0xffffff).toString(16).padStart(6, "0");
  }
  const s = String(raw || "").trim();
  if (!s) return null;
  // 支援 #RRGGBB、RRGGBB 與 3 碼簡寫 #RGB
  const hexRaw = s.replace(/^#/, "");
  if (/^[0-9a-fA-F]{6}$/.test(hexRaw)) {
    return "#" + hexRaw.toLowerCase();
  }
  if (/^[0-9a-fA-F]{3}$/.test(hexRaw)) {
    return (
      "#" +
      (
        hexRaw[0] + hexRaw[0] +
        hexRaw[1] + hexRaw[1] +
        hexRaw[2] + hexRaw[2]
      ).toLowerCase()
    );
  }
  // 同時支援 rgb(249, 115, 22) 或 249, 115, 22 格式喔
  const rgbMatch = s.match(/^(?:rgba?\s*\(\s*)?(\d{1,3})\s*[,\s]\s*(\d{1,3})\s*[,\s]\s*(\d{1,3})(?:\s*[,\s][^)]*)?\)?$/i);
  if (rgbMatch) {
    const r = parseInt(rgbMatch[1], 10);
    const g = parseInt(rgbMatch[2], 10);
    const b = parseInt(rgbMatch[3], 10);
    if (r <= 255 && g <= 255 && b <= 255) {
      return rgbToHex(r, g, b);
    }
  }
  return null;
}

function hexToRgb(hex) {
  const clean = normalizeHex(hex) || "#f97316";
  return {
    r: parseInt(clean.slice(1, 3), 16),
    g: parseInt(clean.slice(3, 5), 16),
    b: parseInt(clean.slice(5, 7), 16),
  };
}

function hexToInt(hex) {
  const { r, g, b } = hexToRgb(hex);
  return ((r & 255) << 16) | ((g & 255) << 8) | (b & 255);
}

function rgbToHex(r, g, b) {
  const to2 = (n) => clamp(Math.round(n), 0, 255).toString(16).padStart(2, "0");
  return "#" + to2(r) + to2(g) + to2(b);
}

function rgbToHsl(r, g, b) {
  r /= 255;
  g /= 255;
  b /= 255;
  const max = Math.max(r, g, b);
  const min = Math.min(r, g, b);
  const l = (max + min) / 2;
  let h = 0;
  let s = 0;
  if (max !== min) {
    const d = max - min;
    s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
    switch (max) {
      case r:
        h = (g - b) / d + (g < b ? 6 : 0);
        break;
      case g:
        h = (b - r) / d + 2;
        break;
      default:
        h = (r - g) / d + 4;
        break;
    }
    h /= 6;
  }
  return {
    h: Math.round(h * 360),
    s: Math.round(s * 100),
    l: Math.round(l * 100),
  };
}

function hslToHex(h, s, l) {
  h = ((h % 360) + 360) % 360;
  s = clamp(s, 0, 100) / 100;
  l = clamp(l, 0, 100) / 100;
  const c = (1 - Math.abs(2 * l - 1)) * s;
  const x = c * (1 - Math.abs(((h / 60) % 2) - 1));
  const m = l - c / 2;
  let r = 0;
  let g = 0;
  let b = 0;
  if (h < 60) {
    r = c; g = x;
  } else if (h < 120) {
    r = x; g = c;
  } else if (h < 180) {
    g = c; b = x;
  } else if (h < 240) {
    g = x; b = c;
  } else if (h < 300) {
    r = x; b = c;
  } else {
    r = c; b = x;
  }
  return rgbToHex((r + m) * 255, (g + m) * 255, (b + m) * 255);
}

function readSavedNoWallpaperLook() {
  if (!phoenix.storage || !phoenix.storage.get) return null;
  try {
    const raw = phoenix.storage.get(STORAGE_LOOK_KEY);
    if (!raw || typeof raw !== "object") return null;
    const hex = normalizeHex(raw.hex);
    if (!hex) return null;
    const panelPct = typeof raw.panelPct === "number" ? Math.round(clamp(raw.panelPct, 0, 85)) : 38;
    return { hex, panelPct };
  } catch (_) {
    return null;
  }
}

function saveNoWallpaperLook(look) {
  if (!phoenix.storage) return;
  try {
    if (!look) {
      if (phoenix.storage.delete) phoenix.storage.delete(STORAGE_LOOK_KEY);
      else if (phoenix.storage.remove) phoenix.storage.remove(STORAGE_LOOK_KEY);
      else if (phoenix.storage.set) phoenix.storage.set(STORAGE_LOOK_KEY, null);
    } else if (phoenix.storage.set) {
      phoenix.storage.set(STORAGE_LOOK_KEY, {
        hex: look.hex,
        panelPct: Math.round(clamp(look.panelPct, 0, 85)),
      });
    }
  } catch (_) {}
}

function buildNoWallpaperCss(hex, panelPct) {
  const clean = normalizeHex(hex) || "#f97316";
  const rgb = hexToRgb(clean);
  const strength = clamp((Number(panelPct) || 38) / 85, 0, 1);
  const aSub = (0.06 + strength * 0.14).toFixed(2);
  const aHov = (0.10 + strength * 0.16).toFixed(2);
  const aSel = (0.18 + strength * 0.22).toFixed(2);
  const aAct = (0.24 + strength * 0.24).toFixed(2);
  const aBrd = (0.18 + strength * 0.24).toFixed(2);
  return (
    ":root {\n" +
    `  --accent-color: ${clean};\n` +
    `  --interactive-background-hover: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aHov});\n` +
    `  --interactive-background-selected: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aSel});\n` +
    `  --interactive-background-active: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aAct});\n` +
    `  --interactive-accent-background-hover: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aHov});\n` +
    `  --interactive-accent-background-selected: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aSel});\n` +
    `  --interactive-accent-background-active: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aAct});\n` +
    `  --control-secondary-background-hover: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aHov});\n` +
    `  --control-secondary-background-active: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aSel});\n` +
    `  --control-icon-only-background-hover: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aHov});\n` +
    `  --control-icon-only-background-active: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aSel});\n` +
    `  --togglebutton-background-selected: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aSel});\n` +
    `  --reaction-background-reacted-default: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aSel});\n` +
    `  --background-mod-subtle: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aSub});\n` +
    `  --background-mod-normal: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aHov});\n` +
    `  --background-mod-strong: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aSel});\n` +
    `  --background-modifier-hover: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aHov});\n` +
    `  --background-modifier-selected: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aSel});\n` +
    `  --background-modifier-active: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aAct});\n` +
    `  --ui-border-color: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, ${aBrd});\n` +
    `  --border-focus: ${clean};\n` +
    `  --input-border-active: ${clean};\n` +
    "}\n"
  );
}

function getActiveTheme() {
  if (!phoenix.themes || !phoenix.themes.list) return null;
  try {
    const list = phoenix.themes.list();
    if (!Array.isArray(list)) return null;
    return list.find((t) => t && t.active) || null;
  } catch (_) {
    return null;
  }
}

function getThemeParams(id) {
  if (!id || !phoenix.themes || !phoenix.themes.params) return [];
  try {
    const list = phoenix.themes.params(id);
    return Array.isArray(list) ? list : [];
  } catch (_) {
    return [];
  }
}

function findParam(params, name) {
  for (let i = 0; i < params.length; i++) {
    if (params[i] && params[i].name === name) return params[i];
  }
  return null;
}

const nativeState = {
  libId: null,
  loading: null,
  picking: false,
  pickingColor: false,
};

function ensureWallpaperNative(quiet) {
  if (typeof nativeState.libId === "number") {
    return Promise.resolve(nativeState.libId);
  }
  if (!phoenix.native || typeof phoenix.native.load !== "function") {
    if (!quiet && phoenix.ui && phoenix.ui.toast) {
      phoenix.ui.toast(T.toastNativeNeeded);
    }
    return Promise.resolve(null);
  }
  if (nativeState.loading) {
    return nativeState.loading;
  }
  if (!quiet && phoenix.ui && phoenix.ui.toast) {
    phoenix.ui.toast(T.toastLoadingPicker);
  }
  const req = Promise.resolve(
    phoenix.native.load(WALLPAPER_DLL_URL, WALLPAPER_DLL_SHA256)
  ).then(
    (id) => {
      nativeState.loading = null;
      if (typeof id === "number") {
        nativeState.libId = id;
        return id;
      }
      return null;
    },
    (err) => {
      nativeState.loading = null;
      const msg = String(err || "");
      if (!quiet && phoenix.ui && phoenix.ui.toast) {
        if (msg.indexOf("hasn't allowed") >= 0) {
          phoenix.ui.toast(T.toastNativeNeeded);
        } else {
          phoenix.ui.toast(T.toastPickFailed + msg);
        }
      } else if (phoenix.log && phoenix.log.warn) {
        phoenix.log.warn("wallpaper native load deferred: " + msg);
      }
      return null;
    }
  );
  nativeState.loading = req;
  return req;
}

const studio = {
  hex: "#f97316",
  r: 249,
  g: 115,
  b: 22,
  h: 25,
  s: 95,
  l: 53,
  colorMode: "hsl",
  showHslSliders: true,
  draftColorText: "#F97316",
  dimPct: 48,
  panelPct: 38,
  glowPct: 6,
  tintPct: 0,
  hasTint: false,
  hasGlow: false,
  hasDim: false,
  hasPanel: false,
  hasAccent: false,
  activeId: "",
  cachedThemes: [],
  cachedParamMap: Object.create(null),
  lastAppliedAccent: "",
  lastAppliedCss: "",
  lastAppliedNum: Object.create(null),
  lastSyncMs: 0,
  lastCommitMs: 0,
  pendingAccent: null,
  pendingNums: Object.create(null),
  flushQueued: false,
  panelSyncGen: 0,
  unloaded: false,
  panel: null,
};

let settingsObj = null;
let syncingSettings = false;

// 在配色或滑桿「確定落定」後同步回設定彈窗物件，避免 2D 調色盤／/bg／重置數值後設定頁仍顯示舊數字喔
function syncSettingsMirror() {
  if (!settingsObj || syncingSettings || studio.unloaded) return;
  syncingSettings = true;
  try {
    const hexUp = studio.hex.toUpperCase();
    if (settingsObj.accentColor !== studio.hex) settingsObj.accentColor = studio.hex;
    if (settingsObj.colorCodeInput !== hexUp) settingsObj.colorCodeInput = hexUp;
    if (settingsObj.dimPercent !== studio.dimPct) settingsObj.dimPercent = studio.dimPct;
    if (settingsObj.panelPercent !== studio.panelPct) settingsObj.panelPercent = studio.panelPct;
    if (settingsObj.glowPercent !== studio.glowPct) settingsObj.glowPercent = studio.glowPct;
    if (settingsObj.tintPercent !== studio.tintPct) settingsObj.tintPercent = studio.tintPct;
  } catch (_) {
    // 若載入器不支援寫入設定物件則安全略過，絕不影響正常使用喔
  } finally {
    syncingSettings = false;
  }
}

function applyPluginCssIfChanged(css) {
  if (!phoenix.themes || !phoenix.themes.setCss) return;
  const next = String(css || "");
  if (next === studio.lastAppliedCss) return;
  try {
    phoenix.themes.setCss(next);
    studio.lastAppliedCss = next;
  } catch (err) {
    if (phoenix.log && phoenix.log.warn) {
      phoenix.log.warn("setCss failed: " + String(err));
    }
  }
}

function scheduleDeferredPanelRefresh() {
  if (studio.unloaded) return;
  const gen = ++studio.panelSyncGen;
  if (phoenix.sleep) {
    phoenix.sleep(240).then(
      () => {
        if (!studio.unloaded && gen === studio.panelSyncGen) {
          if (studio.panel && studio.panel.update) refreshPanelFull();
          syncSettingsMirror();
        }
      },
      () => {}
    );
  }
}

function syncFromActiveTheme() {
  studio.lastSyncMs = Date.now();
  const list = phoenix.themes && phoenix.themes.list ? phoenix.themes.list() || [] : [];
  studio.cachedThemes = Array.isArray(list) ? list : [];
  const active = studio.cachedThemes.find((t) => t && t.active) || null;
  studio.activeId = active ? String(active.id) : "";
  studio.cachedParamMap = Object.create(null);
  studio.lastAppliedAccent = "";
  studio.lastAppliedNum = Object.create(null);
  studio.hasDim = false;
  studio.hasPanel = false;
  studio.hasAccent = false;
  studio.hasGlow = false;
  studio.hasTint = false;
  if (!active) {
    const saved = readSavedNoWallpaperLook();
    if (saved) {
      studio.hex = saved.hex;
      studio.draftColorText = studio.hex.toUpperCase();
      studio.panelPct = saved.panelPct;
      const rgb = hexToRgb(studio.hex);
      studio.r = rgb.r;
      studio.g = rgb.g;
      studio.b = rgb.b;
      const hsl = rgbToHsl(rgb.r, rgb.g, rgb.b);
      studio.h = hsl.h;
      studio.s = hsl.s;
      studio.l = clamp(hsl.l, 25, 85);
    }
    return;
  }

  const params = getThemeParams(active.id);
  for (let i = 0; i < params.length; i++) {
    if (params[i] && params[i].name) {
      studio.cachedParamMap[params[i].name] = params[i];
    }
  }
  const pAccent = studio.cachedParamMap.accent;
  if (pAccent && typeof pAccent.value === "string") {
    studio.hasAccent = true;
    studio.hex = normalizeHex(pAccent.value) || "#f97316";
    studio.draftColorText = studio.hex.toUpperCase();
    studio.lastAppliedAccent = studio.hex;
    const rgb = hexToRgb(studio.hex);
    studio.r = rgb.r;
    studio.g = rgb.g;
    studio.b = rgb.b;
    const hsl = rgbToHsl(rgb.r, rgb.g, rgb.b);
    studio.h = hsl.h;
    studio.s = hsl.s;
    studio.l = clamp(hsl.l, 25, 85);
  }
  const pDim = studio.cachedParamMap.dim;
  if (pDim && typeof pDim.value === "number") {
    studio.hasDim = true;
    studio.dimPct = Math.round(clamp(pDim.value * 100, 10, 85));
    studio.lastAppliedNum.dim = Number((studio.dimPct / 100).toFixed(2));
  }
  const pPanel = studio.cachedParamMap.panel;
  if (pPanel && typeof pPanel.value === "number") {
    studio.hasPanel = true;
    studio.panelPct = Math.round(clamp(pPanel.value * 100, 0, 85));
    studio.lastAppliedNum.panel = Number((studio.panelPct / 100).toFixed(2));
  }
  const pGlow = studio.cachedParamMap.glow;
  if (pGlow && typeof pGlow.value === "number") {
    studio.hasGlow = true;
    studio.glowPct = Math.round(clamp(pGlow.value * 100, 0, 30));
    studio.lastAppliedNum.glow = Number((studio.glowPct / 100).toFixed(2));
  }
  const pTint = studio.cachedParamMap.tint;
  if (pTint && typeof pTint.value === "number") {
    studio.hasTint = true;
    studio.tintPct = Math.round(clamp(pTint.value * 100, 0, 35));
    studio.lastAppliedNum.tint = Number((studio.tintPct / 100).toFixed(2));
  }
}

function ensureFreshThemeCache() {
  const now = Date.now();
  if (now - studio.lastSyncMs > 1500) {
    syncFromActiveTheme();
  } else {
    studio.lastSyncMs = now;
  }
}

function flushPendingSlides() {
  if (studio.unloaded) return;
  const hex = studio.pendingAccent;
  studio.pendingAccent = null;
  const nums = studio.pendingNums;
  studio.pendingNums = Object.create(null);
  let changed = false;
  if (hex) {
    applyAccentColor(hex, false, true);
    changed = true;
  }
  for (const k in nums) {
    applyNumericParam(k, nums[k], true, true);
    changed = true;
  }
  studio.lastCommitMs = Date.now();
  // 拖曳滑桿期間只更新最輕量的頂部色碼徽章，等手放開 240ms 後才完整同步面板，滑起來超順不卡頓喔！
  if (changed) {
    refreshPanelHeader();
    scheduleDeferredPanelRefresh();
  }
}

function scheduleSlideCommit() {
  if (studio.unloaded) return;
  // 顏色與框體透明度會重算 CSS 變數，節流 85ms 避免 Intel 內顯重繪卡頓；純著色器參數則保持 45ms 即時流暢喔
  const heavyCss = Boolean(studio.pendingAccent) || ("panel" in studio.pendingNums);
  const interval = heavyCss ? 85 : 45;
  const now = Date.now();
  if (now - studio.lastCommitMs >= interval) {
    flushPendingSlides();
    return;
  }
  if (studio.flushQueued) return;
  studio.flushQueued = true;
  if (phoenix.sleep) {
    phoenix.sleep(interval).then(
      () => {
        studio.flushQueued = false;
        flushPendingSlides();
      },
      () => {
        studio.flushQueued = false;
      }
    );
  } else {
    studio.flushQueued = false;
    flushPendingSlides();
  }
}

function applyAccentColor(hex, showToast, useCache) {
  const clean = normalizeHex(hex) || "#f97316";
  if (useCache && clean === studio.lastAppliedAccent && studio.activeId) {
    return;
  }
  studio.hex = clean;
  studio.draftColorText = clean.toUpperCase();
  const rgb = hexToRgb(clean);
  studio.r = rgb.r;
  studio.g = rgb.g;
  studio.b = rgb.b;
  const hsl = rgbToHsl(rgb.r, rgb.g, rgb.b);
  studio.h = hsl.h;
  studio.s = hsl.s;
  studio.l = clamp(hsl.l, 25, 85);

  const activeId = useCache ? studio.activeId : (getActiveTheme() || {}).id || "";
  const hasAcc = activeId
    ? (useCache ? studio.hasAccent : Boolean(findParam(getThemeParams(activeId), "accent")))
    : false;
  if (activeId && hasAcc) {
    applyPluginCssIfChanged("");
    try {
      phoenix.themes.setParam(activeId, "accent", clean);
      studio.lastAppliedAccent = clean;
    } catch (err) {
      if (phoenix.log && phoenix.log.warn) {
        phoenix.log.warn("setParam accent failed: " + String(err));
      }
    }
  } else if (phoenix.themes && phoenix.themes.setCss) {
    // 沒有背景主題、或套用了不含 @param accent 的第三方主題時，仍可用輕量 CSS 覆蓋配色喔
    const css = buildNoWallpaperCss(clean, studio.panelPct);
    applyPluginCssIfChanged(css);
    studio.lastAppliedAccent = clean;
    if (!activeId) {
      saveNoWallpaperLook({ hex: clean, panelPct: studio.panelPct });
    }
  }

  refreshPanelHeader();
  if (showToast && phoenix.ui && phoenix.ui.toast) {
    phoenix.ui.toast(T.toastAppliedColor + clean.toUpperCase());
  }
}

function applyNumericParam(name, value, quiet, useCache) {
  const numVal = Number(value.toFixed(2));
  if (useCache && studio.lastAppliedNum[name] === numVal) {
    return;
  }
  const activeId = useCache ? studio.activeId : (getActiveTheme() || {}).id || "";
  if (!activeId) {
    if (name === "panel" && phoenix.themes && phoenix.themes.setCss) {
      studio.panelPct = Math.round(clamp(numVal * 100, 0, 85));
      applyPluginCssIfChanged(buildNoWallpaperCss(studio.hex, studio.panelPct));
      studio.lastAppliedNum.panel = numVal;
      saveNoWallpaperLook({ hex: studio.hex, panelPct: studio.panelPct });
      return;
    }
    if (!quiet && phoenix.ui && phoenix.ui.toast) phoenix.ui.toast(T.toastNoTheme);
    return;
  }
  const hasParam = useCache
    ? Boolean(studio.cachedParamMap[name])
    : Boolean(findParam(getThemeParams(activeId), name));
  if (!hasParam) return;
  try {
    phoenix.themes.setParam(activeId, name, numVal);
    studio.lastAppliedNum[name] = numVal;
  } catch (err) {
    if (phoenix.log && phoenix.log.warn) {
      phoenix.log.warn(`setParam ${name} failed: ` + String(err));
    }
  }
}

async function pickWallpaperFlow() {
  if (nativeState.picking) {
    if (phoenix.ui && phoenix.ui.toast) phoenix.ui.toast(T.toastPickBusy);
    return;
  }
  syncFromActiveTheme();
  // 在 await 載入原生 DLL 之前就先上鎖，避免連點兩下同時開出兩個選檔視窗喔！
  nativeState.picking = true;
  refreshPanelFull();
  try {
    const libId = await ensureWallpaperNative(false);
    if (studio.unloaded || typeof libId !== "number") return;

    const payload = JSON.stringify({
      accent: studio.hex,
      dim: (studio.dimPct / 100).toFixed(2),
      panel: (studio.panelPct / 100).toFixed(2),
      glow: (studio.glowPct / 100).toFixed(2),
      tint: (studio.tintPct / 100).toFixed(2),
      lang: IS_EN ? "en" : "zh",
    });
    const startReply = phoenix.native.call(libId, "start_pick_wallpaper", payload) || "";
    if (startReply === "BUSY") {
      if (phoenix.ui && phoenix.ui.toast) phoenix.ui.toast(T.toastPickBusy);
      return;
    }
    if (startReply !== "STARTED") {
      if (phoenix.ui && phoenix.ui.toast) {
        phoenix.ui.toast(T.toastPickFailed + startReply.replace(/^ERR:/, ""));
      }
      return;
    }

    // Poll worker thread non-blockingly so Discord stays 100% responsive while choosing file
    const maxPolls = 4000; // ~10 min max
    for (let i = 0; i < maxPolls; i++) {
      if (studio.unloaded) return;
      if (phoenix.sleep) {
        await phoenix.sleep(150);
      } else {
        break;
      }
      if (studio.unloaded) return;
      const st = phoenix.native.call(libId, "poll_pick_wallpaper", "") || "IDLE";
      if (st === "PENDING") continue;
      if (st === "CANCEL" || st === "IDLE") {
        return;
      }
      if (st.indexOf("DONE:") === 0) {
        const themeFile = st.slice(5).trim();
        if (themeFile && phoenix.themes && phoenix.themes.apply) {
          saveNoWallpaperLook(null);
          // 套用新背景主題前先清掉無背景模式的插件 CSS，避免舊配色殘留疊加喔
          applyPluginCssIfChanged("");
          try {
            phoenix.themes.apply(themeFile);
            if (phoenix.ui && phoenix.ui.toast) {
              phoenix.ui.toast(T.toastWallpaperApplied + themeFile.replace(/\.theme\.css$/i, ""));
            }
          } catch (err) {
            if (phoenix.ui && phoenix.ui.toast) {
              phoenix.ui.toast(T.toastPickFailed + String(err));
            }
          }
          syncFromActiveTheme();
          syncSettingsMirror();
          refreshPanelFull();
        }
        return;
      }
      if (st.indexOf("ERR:") === 0) {
        if (phoenix.ui && phoenix.ui.toast) {
          phoenix.ui.toast(T.toastPickFailed + st.slice(4));
        }
        return;
      }
      return;
    }
  } catch (err) {
    if (phoenix.ui && phoenix.ui.toast) {
      phoenix.ui.toast(T.toastPickFailed + String(err));
    }
  } finally {
    nativeState.picking = false;
    if (!studio.unloaded) refreshPanelFull();
  }
}

// 開啟 2D 彩虹光譜「編輯色彩」原生視窗，拖曳時每 65ms 即時同步 Discord 配色，按取消自動恢復原色喔！
async function pickColorWheelFlow() {
  if (nativeState.pickingColor) {
    if (typeof nativeState.libId === "number") {
      try {
        phoenix.native.call(nativeState.libId, "start_pick_color", "");
      } catch (_) {}
    }
    return;
  }
  syncFromActiveTheme();
  // 同樣在 await 前先上鎖，避免首次下載原生元件時連點重複觸發喔
  nativeState.pickingColor = true;
  refreshPanelFull();
  const origHex = studio.hex;
  try {
    const libId = await ensureWallpaperNative(false);
    if (studio.unloaded || typeof libId !== "number") return;

    const payload = JSON.stringify({
      hex: studio.hex,
      lang: IS_EN ? "en" : "zh",
    });
    const startReply = phoenix.native.call(libId, "start_pick_color", payload) || "";
    if (startReply === "BUSY") return;
    if (startReply !== "STARTED") {
      if (phoenix.ui && phoenix.ui.toast) {
        phoenix.ui.toast(T.toastPickFailed + startReply.replace(/^ERR:/, ""));
      }
      return;
    }

    const maxPolls = 9000; // ~10 min max
    let lastLive = studio.hex;
    for (let i = 0; i < maxPolls; i++) {
      if (studio.unloaded) return;
      if (phoenix.sleep) {
        await phoenix.sleep(65);
      } else {
        break;
      }
      if (studio.unloaded) return;
      const st = phoenix.native.call(libId, "poll_pick_color", "") || "IDLE";
      if (st === "PENDING") continue;
      if (st.indexOf("LIVE:") === 0) {
        const liveHex = normalizeHex(st.slice(5).trim());
        if (liveHex && liveHex !== lastLive) {
          lastLive = liveHex;
          applyAccentColor(liveHex, false, true);
        }
        continue;
      }
      if (st.indexOf("DONE:") === 0) {
        const doneHex = normalizeHex(st.slice(5).trim());
        if (doneHex) {
          applyAccentColor(doneHex, true, false);
          syncSettingsMirror();
        }
        refreshPanelFull();
        return;
      }
      if (st === "CANCEL" || st === "IDLE") {
        if (studio.hex !== origHex) {
          applyAccentColor(origHex, false, false);
          syncSettingsMirror();
        }
        refreshPanelFull();
        return;
      }
      if (st.indexOf("ERR:") === 0) {
        if (phoenix.ui && phoenix.ui.toast) {
          phoenix.ui.toast(T.toastPickFailed + st.slice(4));
        }
        return;
      }
      return;
    }
  } catch (err) {
    if (phoenix.ui && phoenix.ui.toast) {
      phoenix.ui.toast(T.toastPickFailed + String(err));
    }
  } finally {
    nativeState.pickingColor = false;
    if (!studio.unloaded) refreshPanelFull();
  }
}

function clearAppearance() {
  saveNoWallpaperLook(null);
  // 同時清除 .theme.css 與無背景模式透過 setCss 注入的自訂配色，才不會殘留舊色調喔
  studio.lastAppliedCss = "__force_clear__";
  applyPluginCssIfChanged("");
  if (phoenix.themes && phoenix.themes.clear) {
    try {
      phoenix.themes.clear();
    } catch (_) {}
  }
  syncFromActiveTheme();
  syncSettingsMirror();
  refreshPanelFull();
  if (phoenix.ui && phoenix.ui.toast) {
    phoenix.ui.toast(T.toastCleared);
  }
}

function buildHeaderItems() {
  return [
    {
      type: "badge",
      text: `${T.badgePrefix}${studio.hex.toUpperCase()} · RGB(${studio.r}, ${studio.g}, ${studio.b})`,
      color: hexToInt(studio.hex),
    },
  ];
}

function refreshPanelHeader() {
  if (studio.panel && studio.panel.setHeader) {
    try {
      studio.panel.setHeader(buildHeaderItems());
    } catch (_) {}
  }
}

function buildPanelSections() {
  const sections = [];

  // 1. Primary in-Discord background image & .theme.css picker button
  sections.push({
    type: "buttons",
    buttons: [
      {
        label: nativeState.picking ? T.btnPicking : T.btnPickWallpaper,
        primary: true,
        onPress() {
          void pickWallpaperFlow();
        },
      },
    ],
  });

  // 2. Installed theme switcher
  const themes = studio.cachedThemes || [];
  const themeOptions = [{ value: "__none__", label: T.optNone }];
  for (let i = 0; i < themes.length; i++) {
    const item = themes[i];
    if (!item || !item.id) continue;
    themeOptions.push({
      value: String(item.id),
      label: item.name ? `${item.name} (${item.id})` : String(item.id),
    });
  }

  sections.push({
    type: "select",
    title: T.secThemeTitle,
    value: studio.activeId || "__none__",
    options: themeOptions,
    onChange(val) {
      if (!val || val === "__none__") {
        clearAppearance();
        return;
      }
      saveNoWallpaperLook(null);
      applyPluginCssIfChanged("");
      try {
        phoenix.themes.apply(val);
        if (phoenix.ui && phoenix.ui.toast) phoenix.ui.toast(T.toastThemeOn + val);
      } catch (err) {
        if (phoenix.ui && phoenix.ui.toast) phoenix.ui.toast(String(err));
      }
      syncFromActiveTheme();
      syncSettingsMirror();
      refreshPanelFull();
    },
  });

  // 3. 12 Quick color swatches
  for (let row = 0; row < 3; row++) {
    const btns = [];
    for (let col = 0; col < 4; col++) {
      const sw = T.swatches[row * 4 + col];
      if (!sw) continue;
      btns.push({
        label: sw.name,
        size: "small",
        primary: studio.hex.toLowerCase() === sw.hex.toLowerCase(),
        onPress() {
          applyAccentColor(sw.hex, true, false);
          syncSettingsMirror();
          refreshPanelFull();
        },
      });
    }
    sections.push({
      type: "buttons",
      title: row === 0 ? T.secPaletteTitle : undefined,
      buttons: btns,
    });
  }

  // 4. Custom color code input (#RRGGBB, #RGB, or R,G,B) + explicit Apply button
  sections.push({
    type: "field",
    title: T.hexFieldTitle,
    value: studio.draftColorText || studio.hex.toUpperCase(),
    onInput(text) {
      studio.draftColorText = String(text || "");
      const s = studio.draftColorText.trim();
      // 輸入完整 6 碼色碼或 rgb(...) 時即時預覽，不重繪輸入框避免游標跳掉喔
      const isFullHex = /^#?[0-9a-fA-F]{6}$/.test(s);
      const isRgb = /^rgba?\s*\(\s*\d{1,3}\s*,\s*\d{1,3}\s*,\s*\d{1,3}\s*\)$/i.test(s);
      if (isFullHex || isRgb) {
        const parsed = normalizeHex(s);
        if (parsed && parsed !== studio.hex) {
          applyAccentColor(parsed, false, false);
        }
      }
    },
  });
  sections.push({
    type: "buttons",
    buttons: [
      {
        label: T.btnApplyColor,
        size: "small",
        onPress() {
          const parsed = normalizeHex(studio.draftColorText);
          if (!parsed) {
            if (phoenix.ui && phoenix.ui.toast) phoenix.ui.toast(T.toastBadColor);
            return;
          }
          applyAccentColor(parsed, true, false);
          syncSettingsMirror();
          refreshPanelFull();
        },
      },
      {
        label: nativeState.pickingColor ? T.btnModeWheelOpen : T.btnModeWheel,
        size: "small",
        primary: true,
        onPress() {
          void pickColorWheelFlow();
        },
      },
      {
        label: T.btnModeHsl,
        size: "small",
        primary: Boolean(studio.showHslSliders),
        onPress() {
          studio.showHslSliders = !studio.showHslSliders;
          refreshPanelFull();
        },
      },
    ],
  });

  // 5. 保留 HSL 調色盤滑桿（色相／飽和度／明度），另顆按鈕改為直接開啟 2D 全彩調色盤喔！
  if (studio.showHslSliders) {
    sections.push({
      type: "slider",
      title: T.hueLabel,
      min: 0,
      max: 360,
      step: 5,
      value: studio.h,
      readout: `${studio.h}°`,
      onSlide(val) {
        const next = Math.round(val);
        if (next === studio.h) return;
        studio.h = next;
        studio.pendingAccent = hslToHex(studio.h, studio.s, studio.l);
        scheduleSlideCommit();
      },
    });
    sections.push({
      type: "slider",
      title: T.satLabel,
      min: 0,
      max: 100,
      step: 5,
      value: studio.s,
      readout: `${studio.s}%`,
      onSlide(val) {
        const next = Math.round(val);
        if (next === studio.s) return;
        studio.s = next;
        studio.pendingAccent = hslToHex(studio.h, studio.s, studio.l);
        scheduleSlideCommit();
      },
    });
    sections.push({
      type: "slider",
      title: T.litLabel,
      min: 25,
      max: 85,
      step: 5,
      value: studio.l,
      readout: `${studio.l}%`,
      onSlide(val) {
        const next = Math.round(val);
        if (next === studio.l) return;
        studio.l = next;
        studio.pendingAccent = hslToHex(studio.h, studio.s, studio.l);
        scheduleSlideCommit();
      },
    });
  }
  sections.push({
    type: "notice",
    message: T.tipNativePicker,
  });

  // 6. Wallpaper & UI box sliders
  if (studio.hasDim) {
    sections.push({
      type: "slider",
      title: T.secDimTitle,
      min: 10,
      max: 85,
      step: 1,
      value: studio.dimPct,
      readout: `${studio.dimPct}%`,
      onSlide(val) {
        const next = Math.round(val);
        if (next === studio.dimPct) return;
        studio.dimPct = next;
        studio.pendingNums.dim = studio.dimPct / 100;
        scheduleSlideCommit();
      },
    });
  }
  if (studio.hasPanel || !studio.activeId) {
    sections.push({
      type: "slider",
      title: T.secPanelTitle,
      min: 0,
      max: 85,
      step: 1,
      value: studio.panelPct,
      readout: `${studio.panelPct}%`,
      onSlide(val) {
        const next = Math.round(val);
        if (next === studio.panelPct) return;
        studio.panelPct = next;
        studio.pendingNums.panel = studio.panelPct / 100;
        scheduleSlideCommit();
      },
    });
  }
  if (studio.hasGlow) {
    sections.push({
      type: "slider",
      title: T.secGlowTitle,
      min: 0,
      max: 30,
      step: 1,
      value: studio.glowPct,
      readout: `${studio.glowPct}%`,
      onSlide(val) {
        const next = Math.round(val);
        if (next === studio.glowPct) return;
        studio.glowPct = next;
        studio.pendingNums.glow = studio.glowPct / 100;
        scheduleSlideCommit();
      },
    });
  }
  if (studio.hasTint) {
    sections.push({
      type: "slider",
      title: T.secTintTitle,
      min: 0,
      max: 35,
      step: 1,
      value: studio.tintPct,
      readout: `${studio.tintPct}%`,
      onSlide(val) {
        const next = Math.round(val);
        if (next === studio.tintPct) return;
        studio.tintPct = next;
        studio.pendingNums.tint = studio.tintPct / 100;
        scheduleSlideCommit();
      },
    });
  }

  // 7. Bottom actions
  sections.push({
    type: "buttons",
    buttons: [
      {
        label: T.btnReset,
        size: "small",
        onPress() {
          resetDefaults();
          refreshPanelFull();
        },
      },
      {
        label: T.btnFolder,
        size: "small",
        onPress() {
          if (phoenix.themes && phoenix.themes.openThemesDir) {
            phoenix.themes.openThemesDir();
          }
        },
      },
      {
        label: T.btnClear,
        size: "small",
        danger: true,
        onPress() {
          clearAppearance();
        },
      },
    ],
  });

  return sections;
}

function refreshPanelFull() {
  if (!studio.panel || !studio.panel.update) return;
  try {
    studio.panel.update({
      title: T.panelTitle,
      header: buildHeaderItems(),
      sections: buildPanelSections(),
    });
  } catch (err) {
    if (phoenix.log && phoenix.log.warn) {
      phoenix.log.warn("panel update failed: " + String(err));
    }
  }
}

function resetDefaults() {
  let defHex = "#f97316";
  let defDim = 0.48;
  let defPanel = 0.38;
  let defGlow = 0.06;
  let defTint = 0.0;
  const active = getActiveTheme();
  if (active) {
    const params = getThemeParams(active.id);
    const pAccent = findParam(params, "accent");
    if (pAccent && typeof pAccent.default === "string") defHex = pAccent.default;
    const pDim = findParam(params, "dim");
    if (pDim && typeof pDim.default === "number") defDim = pDim.default;
    const pPanel = findParam(params, "panel");
    if (pPanel && typeof pPanel.default === "number") defPanel = pPanel.default;
    const pGlow = findParam(params, "glow");
    if (pGlow && typeof pGlow.default === "number") defGlow = pGlow.default;
    const pTint = findParam(params, "tint");
    if (pTint && typeof pTint.default === "number") defTint = pTint.default;
  }
  studio.dimPct = Math.round(clamp(defDim * 100, 10, 85));
  studio.panelPct = Math.round(clamp(defPanel * 100, 0, 85));
  studio.glowPct = Math.round(clamp(defGlow * 100, 0, 30));
  studio.tintPct = Math.round(clamp(defTint * 100, 0, 35));
  applyAccentColor(defHex, false, false);
  if (studio.hasDim) applyNumericParam("dim", studio.dimPct / 100, true, false);
  if (studio.hasPanel || !studio.activeId) {
    applyNumericParam("panel", studio.panelPct / 100, true, false);
  }
  if (studio.hasGlow) applyNumericParam("glow", studio.glowPct / 100, true, false);
  if (studio.hasTint) applyNumericParam("tint", studio.tintPct / 100, true, false);
  syncSettingsMirror();
  if (phoenix.ui && phoenix.ui.toast) phoenix.ui.toast(T.toastReset);
}

function openStudioPanel() {
  syncFromActiveTheme();
  if (studio.panel && studio.panel.close) {
    try {
      studio.panel.close();
    } catch (_) {}
    studio.panel = null;
  }
  if (phoenix.ui && phoenix.ui.showFloatingPanel) {
    try {
      studio.panel = phoenix.ui.showFloatingPanel({
        title: T.panelTitle,
        x: 68,
        y: 68,
        width: 410,
        maxHeight: 680,
        closable: true,
        minimizable: true,
        header: buildHeaderItems(),
        sections: buildPanelSections(),
        onClose() {
          studio.panel = null;
        },
      });
      return;
    } catch (err) {
      if (phoenix.log && phoenix.log.warn) {
        phoenix.log.warn("showFloatingPanel fallback: " + String(err));
      }
    }
  }
  phoenix.ui.openPage({
    title: T.panelTitle,
    sections: buildPanelSections(),
  });
}

function toggleStudioPanel() {
  if (studio.panel && studio.panel.close) {
    try {
      studio.panel.close();
    } catch (_) {}
    studio.panel = null;
  } else {
    openStudioPanel();
  }
}

// 只在「Ember 設定 → 外觀主題」與指令顯示，絕不佔用左下角個人列或聊天頂部列空間喔！
// 先同步目前啟用中主題的真實配色與暗度，讓設定彈窗一打開就顯示正確數值喔！
syncFromActiveTheme();

// 把 2D 全彩彩虹調色盤、色碼輸入與浮動 HSL 面板放最前面，點外觀頁的「調色盤」一開就能直接調色喔！
settingsObj = phoenix.settings.define({
  openColorWheel: {
    type: "button",
    title: T.setColorWheelTitle,
    description: T.setColorWheelDesc,
    onPress() {
      syncFromActiveTheme();
      void pickColorWheelFlow();
    },
  },
  accentColor: {
    type: "color",
    title: T.setAccentTitle,
    description: T.setAccentDesc,
    default: studio.hex,
    onChange(val) {
      if (syncingSettings) return;
      const parsed = normalizeHex(val);
      if (!parsed || parsed === studio.hex) return;
      ensureFreshThemeCache();
      // 拖曳設定彈窗內的 2D 調色盤時改走節流管線且不狂刷通知，滑起來超順喔！
      studio.pendingAccent = parsed;
      scheduleSlideCommit();
    },
  },
  colorCodeInput: {
    type: "text",
    title: T.setColorCodeTitle,
    description: T.setColorCodeDesc,
    default: studio.hex.toUpperCase(),
    onChange(val) {
      if (syncingSettings) return;
      const parsed = normalizeHex(val);
      if (!parsed) return;
      syncFromActiveTheme();
      if (parsed !== studio.hex) {
        applyAccentColor(parsed, true, false);
        syncSettingsMirror();
        refreshPanelFull();
      }
    },
  },
  openStudio: {
    type: "button",
    title: T.setOpenTitle,
    description: T.setOpenDesc,
    onPress() {
      openStudioPanel();
    },
  },
  dimPercent: {
    type: "slider",
    title: T.setDimTitle,
    min: 10,
    max: 85,
    step: 1,
    default: studio.dimPct,
    onChange(val) {
      if (syncingSettings) return;
      const next = Math.round(clamp(val, 10, 85));
      if (next === studio.dimPct) return;
      ensureFreshThemeCache();
      studio.dimPct = next;
      studio.pendingNums.dim = studio.dimPct / 100;
      scheduleSlideCommit();
    },
  },
  panelPercent: {
    type: "slider",
    title: T.setPanelTitle,
    min: 0,
    max: 85,
    step: 1,
    default: studio.panelPct,
    onChange(val) {
      if (syncingSettings) return;
      const next = Math.round(clamp(val, 0, 85));
      if (next === studio.panelPct) return;
      ensureFreshThemeCache();
      studio.panelPct = next;
      studio.pendingNums.panel = studio.panelPct / 100;
      scheduleSlideCommit();
    },
  },
  glowPercent: {
    type: "slider",
    title: T.setGlowTitle,
    min: 0,
    max: 30,
    step: 1,
    default: studio.glowPct,
    onChange(val) {
      if (syncingSettings) return;
      const next = Math.round(clamp(val, 0, 30));
      if (next === studio.glowPct) return;
      ensureFreshThemeCache();
      studio.glowPct = next;
      studio.pendingNums.glow = studio.glowPct / 100;
      scheduleSlideCommit();
    },
  },
  tintPercent: {
    type: "slider",
    title: T.setTintTitle,
    min: 0,
    max: 35,
    step: 1,
    default: studio.tintPct,
    onChange(val) {
      if (syncingSettings) return;
      const next = Math.round(clamp(val, 0, 35));
      if (next === studio.tintPct) return;
      ensureFreshThemeCache();
      studio.tintPct = next;
      studio.pendingNums.tint = studio.tintPct / 100;
      scheduleSlideCommit();
    },
  },
  pickWallpaperBtn: {
    type: "button",
    title: T.setPickTitle,
    description: T.setPickDesc,
    onPress() {
      syncFromActiveTheme();
      void pickWallpaperFlow();
    },
  },
  clearThemeBtn: {
    type: "button",
    title: T.setClearTitle,
    onPress() {
      clearAppearance();
    },
  },
  resetDefaultsBtn: {
    type: "button",
    title: T.setResetTitle,
    onPress() {
      syncFromActiveTheme();
      resetDefaults();
      refreshPanelFull();
    },
  },
  openFolderBtn: {
    type: "button",
    title: T.setFolderTitle,
    onPress() {
      if (phoenix.themes && phoenix.themes.openThemesDir) {
        phoenix.themes.openThemesDir();
      }
    },
  },
});

if (studio.activeId) {
  syncSettingsMirror();
}

// Restore persisted no-wallpaper custom colors on startup when no .theme.css is active
if (!studio.activeId) {
  const savedLook = readSavedNoWallpaperLook();
  if (savedLook && phoenix.themes && phoenix.themes.setCss) {
    applyPluginCssIfChanged(buildNoWallpaperCss(savedLook.hex, savedLook.panelPct));
    studio.lastAppliedAccent = savedLook.hex;
  }
}

// 不在 Discord 啟動時偷跑預載原生 DLL，等使用者真正點擊「上傳背景」或「全彩調色盤」時才跳出 Allow Native Code 授權視窗，避免誤按取消喔！

// 重載插件時乾淨釋放浮動面板，絕不殘留重複監聽或記憶體洩漏喔
if (typeof phoenix.onUnload === "function") {
  try {
    phoenix.onUnload(() => {
      studio.unloaded = true;
      studio.panelSyncGen++;
      if (studio.panel && studio.panel.close) {
        try {
          studio.panel.close();
        } catch (_) {}
        studio.panel = null;
      }
    });
  } catch (_) {}
}

phoenix.commands.register({
  name: "bg",
  description: T.cmdBgDesc,
  execute() {
    openStudioPanel();
  },
});

phoenix.commands.register({
  name: "wallpaper",
  description: T.cmdWallDesc,
  execute() {
    syncFromActiveTheme();
    void pickWallpaperFlow();
  },
});
