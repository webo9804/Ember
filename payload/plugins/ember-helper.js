// @description {{DESC:Ember 小幫手：提供 /ember 插件總覽、/serverinfo 伺服器資訊與訊息複製純文字|Ember Helper: adds /ember overview, /serverinfo stats, and Copy Plain Text}}
// @version 2.2.0
// @author Ember
// @permissions gateway

const EMBER_LANG = "{{LANG}}";
const IS_EN = EMBER_LANG === "en";

const T = IS_EN
  ? {
      openGuideTitle: "Plugin Overview",
      guidePageTitle: "Ember",
      guideSections: [
        {
          type: "text",
          title: "Settings",
          text:
            "User Settings -> Sunbird / Ember Settings:\n" +
            "• Plugins: toggle features and open plugin settings\n" +
            "• Themes: switch wallpapers\n" +
            "• Top toolbar palette button or /bg: adjust color palette, dimness, and channel/UI box opacity",
        },
        {
          type: "text",
          title: "Installed Plugins",
          text:
            "• ember-theme: color palette, dimness & channel/UI box opacity (/bg)\n" +
            "• ember-emoji: cross-server :emoji:, /emoji & /sticker\n" +
            "• desktop-themes & shader-background: wallpaper & theme engine\n" +
            "• message-logger: keep deleted & edited messages\n" +
            "• permissions-viewer, taptap, fix-embeds, spotify-tweaks, no-telemetry, clear-urls, image-zoom, view-icons, member-count, quick-delete",
        },
      ],
      cmdDesc: "Open Ember plugin overview",
      serverCmdDesc: "Show current server info",
      needChannel: "Open a server channel first.",
      noChCache: "Channel not cached yet.",
      isDm: "This is a DM.",
      noGuildCache: "Server not cached yet.",
      srvTitle: (n) => n || "Server Info",
      srvBasic: "Details",
      srvLines: (p, id, m, c, e, s) =>
        `• Name: ${p.name || "Unknown"}\n` +
        `• ID: ${id}\n` +
        `• Owner ID: ${p.owner_id || "Unknown"}\n` +
        `• Members: ${m}\n` +
        `• Channels: ${c}\n` +
        `• Emojis: ${e}\n` +
        `• Stickers: ${s}`,
      unknown: "Unknown",
      copyIdBtn: "Copy ID",
      copiedIdToast: "Copied Server ID.",
      errSrv: "Error: ",
      copyMsgLabel: "Copy Text",
      copiedMsgToast: "Copied.",
    }
  : {
      openGuideTitle: "插件功能總覽",
      guidePageTitle: "Ember",
      guideSections: [
        {
          type: "text",
          title: "設定位置",
          text:
            "使用者設定 → Ember 設定：\n" +
            "• 插件管理：開關插件與細部設定\n" +
            "• 外觀主題：切換背景主題\n" +
            "• 上方工具列調色盤圖示或輸入 /bg：調整調色盤、背景暗度與頻道框體透明度",
        },
        {
          type: "text",
          title: "已安裝插件",
          text:
            "• ember-theme：調色盤、背景暗度與頻道/介面框體調整（/bg）\n" +
            "• ember-emoji：跨群 :表情:、/emoji、/sticker\n" +
            "• desktop-themes ＋ shader-background：原生背景圖與主題引擎\n" +
            "• message-logger：防撤回與編輯紀錄\n" +
            "• permissions-viewer、taptap、fix-embeds、spotify-tweaks、no-telemetry、clear-urls、image-zoom、view-icons、member-count、quick-delete",
        },
      ],
      cmdDesc: "開啟 Ember 插件總覽",
      serverCmdDesc: "查看目前伺服器資訊",
      needChannel: "請先進入任一伺服器頻道。",
      noChCache: "尚未快取此頻道資訊。",
      isDm: "目前在私訊頻道中。",
      noGuildCache: "尚未快取此伺服器資訊。",
      srvTitle: (n) => n || "伺服器資訊",
      srvBasic: "資訊",
      srvLines: (p, id, m, c, e, s) =>
        `• 名稱：${p.name || "未知"}\n` +
        `• ID：${id}\n` +
        `• 擁有者 ID：${p.owner_id || "未知"}\n` +
        `• 成員：${m}\n` +
        `• 頻道：${c}\n` +
        `• 表情：${e}\n` +
        `• 貼圖：${s}`,
      unknown: "未知",
      copyIdBtn: "複製 ID",
      copiedIdToast: "已複製伺服器 ID。",
      errSrv: "讀取失敗：",
      copyMsgLabel: "複製純文字",
      copiedMsgToast: "已複製。",
    };

phoenix.settings.define({
  openGuide: {
    type: "button",
    title: T.openGuideTitle,
    onPress() {
      showGuide();
    },
  },
});

function showGuide() {
  phoenix.ui.openPage({
    title: T.guidePageTitle,
    sections: T.guideSections,
  });
}

phoenix.commands.register({
  name: "ember",
  description: T.cmdDesc,
  execute() {
    showGuide();
  },
});

phoenix.commands.register({
  name: "serverinfo",
  description: T.serverCmdDesc,
  async execute(_args, ctx) {
    if (!ctx.channelId) { ctx.reply(T.needChannel); return; }
    try {
      const chPad = String(ctx.channelId).padStart(20, "0");
      const chRows = await phoenix.stores.sql(
        "SELECT k, CAST(v AS TEXT) AS v FROM channels WHERE k GLOB '*:' || ? LIMIT 1",
        chPad
      );
      if (!chRows || chRows.length === 0) { ctx.reply(T.noChCache); return; }
      const guildPad = String(chRows[0].k || "").split(":")[0];
      if (!guildPad || guildPad === "00000000000000000000") { ctx.reply(T.isDm); return; }
      const gRows = await phoenix.stores.sql(
        "SELECT CAST(v AS TEXT) AS v FROM guilds WHERE k = ? LIMIT 1",
        guildPad
      );
      if (!gRows || gRows.length === 0) { ctx.reply(T.noGuildCache); return; }
      const guild = JSON.parse(gRows[0].v);
      const props = guild.properties || guild;
      const chCountRows = await phoenix.stores.sql(
        "SELECT count(*) AS c FROM channels WHERE k GLOB ? || ':*'",
        guildPad
      );
      const eRows = await phoenix.stores.sql(
        "SELECT CAST(v AS TEXT) AS v FROM guild_emojis WHERE k = ? LIMIT 1",
        guildPad
      );
      const sRows = await phoenix.stores.sql(
        "SELECT CAST(v AS TEXT) AS v FROM guild_stickers WHERE k = ? LIMIT 1",
        guildPad
      );
      const emojiCount = eRows && eRows[0] && eRows[0].v ? JSON.parse(eRows[0].v).length : 0;
      const stickerCount = sRows && sRows[0] && sRows[0].v ? JSON.parse(sRows[0].v).length : 0;
      const channelCount = chCountRows && chCountRows[0] ? Number(chCountRows[0].c) : 0;
      const memberCount = guild.member_count != null ? guild.member_count : T.unknown;
      const srvId = String(props.id || guildPad.replace(/^0+/, ""));

      phoenix.ui.openPage({
        title: T.srvTitle(props.name),
        sections: [
          {
            type: "text",
            title: T.srvBasic,
            text: T.srvLines(props, srvId, memberCount, channelCount, emojiCount, stickerCount),
          },
          {
            type: "buttons",
            buttons: [
              {
                label: T.copyIdBtn,
                primary: true,
                onPress() {
                  phoenix.ui.copy(srvId);
                  phoenix.ui.toast(T.copiedIdToast);
                },
              },
            ],
          },
        ],
      });
    } catch (err) {
      ctx.reply(T.errSrv + String(err));
    }
  },
});

phoenix.ui.addMessageAction({
  label: T.copyMsgLabel,
  priority: 10,
  visible(ctx) {
    return Boolean(ctx.message && ctx.message.content);
  },
  onPress(ctx) {
    if (ctx.message && ctx.message.content) {
      phoenix.ui.copy(ctx.message.content);
      phoenix.ui.toast(T.copiedMsgToast);
    }
  },
});
