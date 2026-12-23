// @description {{DESC:Ember 背景與外觀：調色盤、背景暗度與頻道/介面框體調整（/bg）|Ember Appearance: color palette, dimness, and channel/UI box opacity (/bg)}}
// @version 2.2.0
// @author Ember

const EMBER_LANG = "{{LANG}}";
const IS_EN = EMBER_LANG === "en";

const T = IS_EN
  ? {
      panelTitle: "Ember Appearance",
      badgePrefix: "Color ",
      headerBtnLabel: "Ember Appearance",
      secThemeTitle: "Background",
      optNone: "Default Discord",
      secPaletteTitle: "Color Palette",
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
      toastCleared: "Background cleared.",
      toastReset: "Reset to defaults.",
      toastNoTheme: "Select a background theme first.",
      toastThemeOn: "Theme: ",
      cmdDesc: "Open Ember Appearance panel",
      setOpenTitle: "Open Appearance Panel",
      setOpenDesc: "Adjust colors, dimness, and channel/UI boxes live",
      setHeaderTitle: "Top Bar Shortcut",
      setHeaderDesc: "Show palette button in the top toolbar",
      setQuickTitle: "Color",
      setDimTitle: "Background Dim (%)",
      setPanelTitle: "Channel & UI Box Opacity (%)",
      setGlowTitle: "Edge Glow (%)",
      setResetTitle: "Reset",
      setFolderTitle: "Themes Folder",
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
      panelTitle: "Ember 外觀",
      badgePrefix: "配色 ",
      headerBtnLabel: "Ember 外觀",
      secThemeTitle: "背景主題",
      optNone: "原版外觀",
      secPaletteTitle: "調色盤",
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
      toastNoTheme: "請先套用一張背景主題。",
      toastThemeOn: "已切換：",
      cmdDesc: "開啟 Ember 外觀與調色盤",
      setOpenTitle: "開啟外觀調色盤",
      setOpenDesc: "即時調整配色、背景暗度與頻道/介面框透明度",
      setHeaderTitle: "頂部工具列快捷鈕",
      setHeaderDesc: "在上方工具列顯示外觀按鈕",
      setQuickTitle: "主題配色",
      setDimTitle: "背景暗度（%）",
      setPanelTitle: "頻道與介面框透明度（%）",
      setGlowTitle: "邊緣微光（%）",
      setResetTitle: "重置設定",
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

function hexToRgb(hex) {
  const s = String(hex || "").trim().replace(/^#/, "");
  if (!/^[0-9a-fA-F]{6}$/.test(s)) return { r: 249, g: 115, b: 22 };
  return {
    r: parseInt(s.slice(0, 2), 16),
    g: parseInt(s.slice(2, 4), 16),
    b: parseInt(s.slice(4, 6), 16),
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

const studio = {
  hex: "#f97316",
  h: 25,
  s: 95,
  l: 53,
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
  lastAppliedNum: Object.create(null),
  lastCommitMs: 0,
  pendingAccent: null,
  pendingNums: Object.create(null),
  flushQueued: false,
  panel: null,
};

function syncFromActiveTheme() {
  const list = (phoenix.themes && phoenix.themes.list) ? (phoenix.themes.list() || []) : [];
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
  if (!active) return;

  const params = getThemeParams(active.id);
  for (let i = 0; i < params.length; i++) {
    if (params[i] && params[i].name) {
      studio.cachedParamMap[params[i].name] = params[i];
    }
  }
  const pAccent = studio.cachedParamMap.accent;
  if (pAccent && typeof pAccent.value === "string") {
    studio.hasAccent = true;
    studio.hex = pAccent.value.toLowerCase();
    studio.lastAppliedAccent = studio.hex;
    const rgb = hexToRgb(studio.hex);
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

function flushPendingSlides() {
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
  if (changed) refreshPanelFull();
}

function scheduleSlideCommit() {
  const now = Date.now();
  if (now - studio.lastCommitMs >= 40) {
    flushPendingSlides();
    return;
  }
  if (studio.flushQueued) return;
  studio.flushQueued = true;
  if (phoenix.sleep) {
    phoenix.sleep(45).then(() => {
      studio.flushQueued = false;
      flushPendingSlides();
    }, () => {
      studio.flushQueued = false;
    });
  } else {
    studio.flushQueued = false;
    flushPendingSlides();
  }
}

function applyAccentColor(hex, showToast, useCache) {
  const clean = String(hex || "#f97316").toLowerCase();
  if (useCache && clean === studio.lastAppliedAccent && studio.activeId) {
    return;
  }
  studio.hex = clean;
  const rgb = hexToRgb(clean);
  const hsl = rgbToHsl(rgb.r, rgb.g, rgb.b);
  studio.h = hsl.h;
  studio.s = hsl.s;
  studio.l = clamp(hsl.l, 25, 85);

  const activeId = useCache ? studio.activeId : ((getActiveTheme() || {}).id || "");
  if (activeId) {
    const hasAcc = useCache ? studio.hasAccent : Boolean(findParam(getThemeParams(activeId), "accent"));
    if (hasAcc) {
      try {
        phoenix.themes.setParam(activeId, "accent", clean);
        studio.lastAppliedAccent = clean;
      } catch (err) {
        if (phoenix.log && phoenix.log.warn) phoenix.log.warn("setParam accent failed: " + String(err));
      }
    }
  } else if (phoenix.themes && phoenix.themes.setCss) {
    const css =
      ":root {\n" +
      `  --accent-color: ${clean};\n` +
      `  --interactive-background-hover: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.16);\n` +
      `  --interactive-background-selected: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.26);\n` +
      `  --interactive-background-active: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.34);\n` +
      `  --interactive-accent-background-hover: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.22);\n` +
      `  --interactive-accent-background-selected: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.32);\n` +
      `  --interactive-accent-background-active: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.40);\n` +
      `  --control-secondary-background-hover: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.18);\n` +
      `  --control-secondary-background-active: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.26);\n` +
      `  --control-icon-only-background-hover: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.18);\n` +
      `  --control-icon-only-background-active: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.28);\n` +
      `  --togglebutton-background-selected: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.28);\n` +
      `  --reaction-background-reacted-default: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.24);\n` +
      `  --background-mod-subtle: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.12);\n` +
      `  --background-mod-normal: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.20);\n` +
      `  --background-mod-strong: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.28);\n` +
      `  --background-modifier-hover: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.16);\n` +
      `  --background-modifier-selected: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.26);\n` +
      `  --background-modifier-active: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.34);\n` +
      `  --ui-border-color: rgba(${rgb.r}, ${rgb.g}, ${rgb.b}, 0.28);\n` +
      `  --input-border-active: ${clean};\n` +
      "}\n";
    try {
      phoenix.themes.setCss(css);
      studio.lastAppliedAccent = clean;
    } catch (err) {
      if (phoenix.log && phoenix.log.warn) phoenix.log.warn("setCss failed: " + String(err));
    }
  }

  refreshPanelHeader();
  if (showToast) {
    phoenix.ui.toast(T.toastAppliedColor + clean.toUpperCase());
  }
}

function applyNumericParam(name, value, quiet, useCache) {
  const numVal = Number(value.toFixed(2));
  if (useCache && studio.lastAppliedNum[name] === numVal) {
    return;
  }
  const activeId = useCache ? studio.activeId : ((getActiveTheme() || {}).id || "");
  if (!activeId) {
    if (!quiet) phoenix.ui.toast(T.toastNoTheme);
    return;
  }
  const hasParam = useCache ? Boolean(studio.cachedParamMap[name]) : Boolean(findParam(getThemeParams(activeId), name));
  if (!hasParam) return;
  try {
    phoenix.themes.setParam(activeId, name, numVal);
    studio.lastAppliedNum[name] = numVal;
  } catch (err) {
    if (phoenix.log && phoenix.log.warn) phoenix.log.warn(`setParam ${name} failed: ` + String(err));
  }
}

function buildHeaderItems() {
  return [
    {
      type: "badge",
      text: T.badgePrefix + studio.hex.toUpperCase(),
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
        try {
          phoenix.themes.clear();
          phoenix.ui.toast(T.toastCleared);
        } catch (_) {}
      } else {
        try {
          phoenix.themes.apply(val);
          phoenix.ui.toast(T.toastThemeOn + val);
        } catch (err) {
          phoenix.ui.toast(String(err));
        }
      }
      syncFromActiveTheme();
      refreshPanelFull();
    },
  });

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
          applyAccentColor(sw.hex, true);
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
  if (studio.hasPanel) {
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
          if (phoenix.themes && phoenix.themes.clear) {
            phoenix.themes.clear();
          }
          syncFromActiveTheme();
          refreshPanelFull();
          phoenix.ui.toast(T.toastCleared);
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
    if (phoenix.log && phoenix.log.warn) phoenix.log.warn("panel update failed: " + String(err));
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
  applyAccentColor(defHex, false);
  if (studio.hasDim) applyNumericParam("dim", studio.dimPct / 100, true);
  if (studio.hasPanel) applyNumericParam("panel", studio.panelPct / 100, true);
  if (studio.hasGlow) applyNumericParam("glow", studio.glowPct / 100, true);
  if (studio.hasTint) applyNumericParam("tint", studio.tintPct / 100, true);
  phoenix.ui.toast(T.toastReset);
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
        width: 400,
        maxHeight: 620,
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
      if (phoenix.log && phoenix.log.warn) phoenix.log.warn("showFloatingPanel fallback: " + String(err));
    }
  }
  phoenix.ui.openPage({
    title: T.panelTitle,
    sections: buildPanelSections(),
  });
}

let headerBtnRemover = null;
function syncHeaderButton(show) {
  if (headerBtnRemover) {
    try {
      headerBtnRemover();
    } catch (_) {}
    headerBtnRemover = null;
  }
  if (show && phoenix.ui && phoenix.ui.addHeaderButton) {
    try {
      headerBtnRemover = phoenix.ui.addHeaderButton({
        icon: "PaintPalette",
        label: T.headerBtnLabel,
        priority: 5,
        onPress() {
          if (studio.panel && studio.panel.close) {
            try {
              studio.panel.close();
            } catch (_) {}
            studio.panel = null;
          } else {
            openStudioPanel();
          }
        },
      });
    } catch (err) {
      if (phoenix.log && phoenix.log.warn) phoenix.log.warn("addHeaderButton skipped: " + String(err));
    }
  }
}

const settings = phoenix.settings.define({
  openStudio: {
    type: "button",
    title: T.setOpenTitle,
    description: T.setOpenDesc,
    onPress() {
      openStudioPanel();
    },
  },
  showHeaderBtn: {
    type: "switch",
    title: T.setHeaderTitle,
    description: T.setHeaderDesc,
    default: true,
    onChange(on) {
      syncHeaderButton(Boolean(on));
    },
  },
  quickPalette: {
    type: "select",
    title: T.setQuickTitle,
    default: "#f97316",
    options: T.swatches.map((sw) => ({ value: sw.hex, label: `${sw.name} (${sw.hex.toUpperCase()})` })),
    onChange(val) {
      applyAccentColor(val, true);
      refreshPanelFull();
    },
  },
  dimPercent: {
    type: "slider",
    title: T.setDimTitle,
    min: 10,
    max: 85,
    step: 1,
    default: 48,
    onChange(val) {
      studio.dimPct = Math.round(val);
      applyNumericParam("dim", studio.dimPct / 100, false);
      refreshPanelFull();
    },
  },
  panelPercent: {
    type: "slider",
    title: T.setPanelTitle,
    min: 0,
    max: 85,
    step: 1,
    default: 38,
    onChange(val) {
      studio.panelPct = Math.round(val);
      applyNumericParam("panel", studio.panelPct / 100, false);
      refreshPanelFull();
    },
  },
  glowPercent: {
    type: "slider",
    title: T.setGlowTitle,
    min: 0,
    max: 30,
    step: 1,
    default: 6,
    onChange(val) {
      studio.glowPct = Math.round(val);
      applyNumericParam("glow", studio.glowPct / 100, false);
      refreshPanelFull();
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

syncHeaderButton(Boolean(settings.showHeaderBtn));

phoenix.commands.register({
  name: "bg",
  description: T.cmdDesc,
  execute() {
    openStudioPanel();
  },
});
