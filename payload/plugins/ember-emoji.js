// @description {{DESC:Ember 跨群表情與貼圖：輸入 :表情名稱: 或 /emoji、/sticker 自動轉圖片連結|Ember Emojis & Stickers: converts :emoji: shortcodes and adds /emoji and /sticker}}
// @version 2.2.0
// @author Ember
// @permissions gateway messages

const EMBER_LANG = "{{LANG}}";
const IS_EN = EMBER_LANG === "en";

const T = IS_EN
  ? {
      autoTitle: "Auto-convert :emoji: on send",
      autoDesc: "Convert cross-server :emoji: shortcodes into image links",
      linkTitle: "Compact link format",
      linkDesc: "Hide raw URL with markdown link",
      eSizeTitle: "Emoji size",
      eSizes: [
        { value: "32", label: "32px" },
        { value: "48", label: "48px" },
        { value: "64", label: "64px" },
        { value: "96", label: "96px" },
        { value: "128", label: "128px" },
      ],
      sSizeTitle: "Sticker size",
      sSizes: [
        { value: "128", label: "128px" },
        { value: "160", label: "160px" },
        { value: "240", label: "240px" },
        { value: "320", label: "320px" },
      ],
      emojiCmdDesc: "Send a custom emoji from any server",
      emojiOptDesc: "Emoji name",
      animatedTag: " (GIF)",
      emojiEmpty: "Enter an emoji name, e.g. /emoji laugh.",
      emojiNotFound: (v, n) => `No emoji matching "${v}" (${n} cached).`,
      emojiLoading: "Loading server emojis, please try again in a second.",
      stickerCmdDesc: "Send a sticker from any server",
      stickerOptDesc: "Sticker name",
      stickerEmpty: "Enter a sticker name.",
      stickerNotFound: (v, n) => `No sticker matching "${v}" (${n} cached).`,
      stickerLoading: "Loading server stickers, please try again in a second.",
    }
  : {
      autoTitle: "自動轉換 :表情名稱:",
      autoDesc: "送出訊息時將跨群表情轉為圖片連結",
      linkTitle: "隱藏網址",
      linkDesc: "使用精簡連結格式顯示圖片",
      eSizeTitle: "表情尺寸",
      eSizes: [
        { value: "32", label: "32px" },
        { value: "48", label: "48px" },
        { value: "64", label: "64px" },
        { value: "96", label: "96px" },
        { value: "128", label: "128px" },
      ],
      sSizeTitle: "貼圖尺寸",
      sSizes: [
        { value: "128", label: "128px" },
        { value: "160", label: "160px" },
        { value: "240", label: "240px" },
        { value: "320", label: "320px" },
      ],
      emojiCmdDesc: "搜尋並送出任意伺服器的自訂表情",
      emojiOptDesc: "表情名稱",
      animatedTag: "（動態）",
      emojiEmpty: "請輸入表情名稱，例如 /emoji laugh。",
      emojiNotFound: (v, n) => `找不到「${v}」（共 ${n} 個表情）。`,
      emojiLoading: "正在載入伺服器表情，請 1 秒後再試一次。",
      stickerCmdDesc: "搜尋並送出任意伺服器的貼圖",
      stickerOptDesc: "貼圖名稱",
      stickerEmpty: "請輸入貼圖名稱。",
      stickerNotFound: (v, n) => `找不到「${v}」（共 ${n} 張貼圖）。`,
      stickerLoading: "正在載入伺服器貼圖，請 1 秒後再試一次。",
    };

const settings = phoenix.settings.define({
  autoConvert: {
    type: "switch",
    title: T.autoTitle,
    description: T.autoDesc,
    default: true,
  },
  useHyperlink: {
    type: "switch",
    title: T.linkTitle,
    description: T.linkDesc,
    default: true,
  },
  emojiSize: {
    type: "select",
    title: T.eSizeTitle,
    default: "48",
    options: T.eSizes,
  },
  stickerSize: {
    type: "select",
    title: T.sSizeTitle,
    default: "160",
    options: T.sSizes,
  },
});

const CACHE_TTL_MS = 60000;
let emojiList = [];
let emojiByLower = Object.create(null);
let stickerList = [];
let lastLoaded = 0;
let loadingPromise = null;

function buildEmojiUrl(emoji) {
  const size = Number(settings.emojiSize) || 48;
  const ext = emoji.animated ? "gif" : "webp";
  const url = `https://cdn.discordapp.com/emojis/${emoji.id}.${ext}?size=${size}&quality=lossless`;
  return settings.useHyperlink ? `[${emoji.name}](${url})` : url;
}

function buildStickerUrl(sticker) {
  const size = Number(settings.stickerSize) || 160;
  const ext = sticker.format_type === 4 ? "gif" : "png";
  const url = `https://media.discordapp.net/stickers/${sticker.id}.${ext}?size=${size}`;
  return settings.useHyperlink ? `[${sticker.name}](${url})` : url;
}

async function refreshCache(force) {
  const now = Date.now();
  if (!force && lastLoaded > 0 && now - lastLoaded < CACHE_TTL_MS) return;
  if (loadingPromise) return loadingPromise;
  loadingPromise = (async () => {
    try {
      const eRows = await phoenix.stores.sql("SELECT k, CAST(v AS TEXT) AS v FROM guild_emojis");
      const nextEmojis = [];
      const nextMap = Object.create(null);
      if (Array.isArray(eRows)) {
        for (let i = 0; i < eRows.length; i++) {
          const raw = eRows[i] && eRows[i].v;
          if (!raw) continue;
          let arr;
          try { arr = JSON.parse(raw); } catch (_) { continue; }
          if (!Array.isArray(arr)) continue;
          for (let j = 0; j < arr.length; j++) {
            const e = arr[j];
            if (!e || !e.id || !e.name || e.available === false) continue;
            const entry = { id: String(e.id), name: String(e.name), animated: Boolean(e.animated) };
            nextEmojis.push(entry);
            const key = entry.name.toLowerCase();
            if (!nextMap[key] || (entry.animated && !nextMap[key].animated)) {
              nextMap[key] = entry;
            }
          }
        }
      }
      emojiList = nextEmojis;
      emojiByLower = nextMap;

      const sRows = await phoenix.stores.sql("SELECT k, CAST(v AS TEXT) AS v FROM guild_stickers");
      const nextStickers = [];
      if (Array.isArray(sRows)) {
        for (let i = 0; i < sRows.length; i++) {
          const raw = sRows[i] && sRows[i].v;
          if (!raw) continue;
          let arr;
          try { arr = JSON.parse(raw); } catch (_) { continue; }
          if (!Array.isArray(arr)) continue;
          for (let j = 0; j < arr.length; j++) {
            const s = arr[j];
            if (!s || !s.id || !s.name || s.available === false || s.format_type === 3) continue;
            nextStickers.push({ id: String(s.id), name: String(s.name), format_type: Number(s.format_type) || 1 });
          }
        }
      }
      stickerList = nextStickers;
      lastLoaded = Date.now();
    } catch (err) {
      if (phoenix.log && phoenix.log.warn) phoenix.log.warn("emoji cache error: " + String(err));
    } finally {
      loadingPromise = null;
    }
  })();
  return loadingPromise;
}

refreshCache(true);

if (phoenix.gateway && phoenix.gateway.guildEmojisUpdate) {
  phoenix.on(phoenix.gateway.guildEmojisUpdate, () => { refreshCache(true); });
}

function replacePlainShortcodes(text) {
  if (!text || text.indexOf(":") === -1) return text;
  const parts = text.split(/(```[\s\S]*?```|`[^`]*`|<a?:[a-zA-Z0-9_]{2,32}:\d{15,22}>|https?:\/\/\S+)/g);
  let changed = false;
  for (let i = 0; i < parts.length; i++) {
    const seg = parts[i];
    if (!seg || seg.startsWith("`") || seg.startsWith("<") || seg.startsWith("http")) continue;
    parts[i] = seg.replace(/:([a-zA-Z0-9_]{2,32}):/g, (full, name) => {
      const hit = emojiByLower[name.toLowerCase()];
      if (!hit) return full;
      changed = true;
      return buildEmojiUrl(hit);
    });
  }
  return changed ? parts.join("") : text;
}

phoenix.messages.onSend((text) => {
  if (!settings.autoConvert) return;
  if (lastLoaded === 0) { refreshCache(false); return; }
  if (Date.now() - lastLoaded > CACHE_TTL_MS) refreshCache(false);
  const next = replacePlainShortcodes(text);
  if (next !== text) return next;
});

phoenix.commands.register({
  name: "emoji",
  description: T.emojiCmdDesc,
  options: [
    {
      name: "name",
      description: T.emojiOptDesc,
      type: "text",
      required: true,
      async autocomplete(typed) {
        await refreshCache(false);
        const q = String(typed || "").trim().toLowerCase();
        const out = [];
        const seen = Object.create(null);
        for (let i = 0; i < emojiList.length && out.length < 25; i++) {
          const e = emojiList[i];
          if (q && e.name.toLowerCase().indexOf(q) === -1) continue;
          if (seen[e.id]) continue;
          seen[e.id] = true;
          out.push({ name: e.animated ? e.name + T.animatedTag : e.name, value: e.id });
        }
        return out;
      },
    },
  ],
  execute(args, ctx) {
    if (lastLoaded === 0 || Date.now() - lastLoaded > CACHE_TTL_MS) {
      refreshCache(false);
    }
    if (emojiList.length === 0 && lastLoaded === 0) {
      ctx.reply(T.emojiLoading);
      return;
    }
    const raw = String((ctx.options && ctx.options.name) || args || "").trim();
    const val = raw.replace(/（動態）$|\s*\(GIF\)$/i, "").trim();
    if (!val) { ctx.reply(T.emojiEmpty); return; }
    const lower = val.toLowerCase();
    let hit = emojiList.find((e) => e.id === val) || emojiByLower[lower];
    if (!hit) {
      hit = emojiList.find((e) => e.name.toLowerCase().indexOf(lower) !== -1);
    }
    if (!hit) { ctx.reply(T.emojiNotFound(val, emojiList.length)); return; }
    return buildEmojiUrl(hit);
  },
});

phoenix.commands.register({
  name: "sticker",
  description: T.stickerCmdDesc,
  options: [
    {
      name: "name",
      description: T.stickerOptDesc,
      type: "text",
      required: true,
      async autocomplete(typed) {
        await refreshCache(false);
        const q = String(typed || "").trim().toLowerCase();
        const out = [];
        const seen = Object.create(null);
        for (let i = 0; i < stickerList.length && out.length < 25; i++) {
          const s = stickerList[i];
          if (q && s.name.toLowerCase().indexOf(q) === -1) continue;
          if (seen[s.id]) continue;
          seen[s.id] = true;
          out.push({ name: s.name, value: s.id });
        }
        return out;
      },
    },
  ],
  execute(args, ctx) {
    if (lastLoaded === 0 || Date.now() - lastLoaded > CACHE_TTL_MS) {
      refreshCache(false);
    }
    if (stickerList.length === 0 && lastLoaded === 0) {
      ctx.reply(T.stickerLoading);
      return;
    }
    const val = String((ctx.options && ctx.options.name) || args || "").trim();
    if (!val) { ctx.reply(T.stickerEmpty); return; }
    const lower = val.toLowerCase();
    const hit =
      stickerList.find((s) => s.id === val) ||
      stickerList.find((s) => s.name.toLowerCase() === lower) ||
      stickerList.find((s) => s.name.toLowerCase().indexOf(lower) !== -1);
    if (!hit) { ctx.reply(T.stickerNotFound(val, stickerList.length)); return; }
    return buildStickerUrl(hit);
  },
});
