# Ember

Discord Phoenix（Rust 版）的一鍵插件安裝工具（支援**繁體中文 / English**）。
預設採用**無損啟動模式（不改寫 `Discord.exe`）**，**完整保留 Discord 官方數位簽章與 Krisp AI 語音降噪**；安裝完成後即可關閉 `Ember.exe`，**所有背景選圖、調色盤、框體透明度與插件商店全部直接在 Discord 內部操作**，重開機與 Discord 自動更新後也會自動持續生效。

> 下載方式：前往右側 **[Releases](../../releases/latest)**，下載單一個 **`Ember.exe`**（或 **`Ember-v2.4.0-win-x64.zip`** 解壓後執行），免安裝額外環境（Windows 10 / 11 x64）。

---

## 快速開始

1. 下載並執行 **`Ember.exe`**（預設繁體中文，右上角可切換 **中文 / EN**）。
2. 安裝器會自動偵測你的 Discord Phoenix，直接點擊 **一鍵安裝**（已安裝時顯示 **更新 / 修復**），完成後點 **開啟 Discord** 或照常開啟原本的 Discord 即可。
3. **一鍵上傳背景圖片**：可以直接在 `Ember.exe` 內的 **背景主題 → 上傳圖片…** 上傳本機 PNG / JPG / BMP 圖片（或 `.theme.css`），也可以直接在 Discord 的 **使用者設定 → Ember 設定 → 外觀主題** 點擊 **「上傳背景」／「調色盤」**（或輸入 `/bg`、`/wallpaper`）即時換圖與調整暗度、配色。

- **保留原廠簽章與 Krisp AI 降噪（`v2.4.0` 預設）**：透過無損啟動器（`EmberLauncher.exe`）在啟動時動態載入插件引擎，完全不修改 `Discord.exe`，官方簽章與 Krisp 降噪 100% 正常運作；若從舊版升級，點擊 **更新 / 修復** 即自動還原原始 `Discord.exe` 並無縫切換至無損模式。
- **全部在 Discord 內操作**：裝完之後不用再打開 `Ember.exe`。
- **預設不預裝多餘插件**：僅提供可自由勾選的內建外觀與調色盤工具，其他插件請於 Discord 內的 **使用者設定 → Ember 設定 → 插件商店** 自由選裝。
- **自動偵測 Discord 路徑**：啟動時自動從執行中行程、系統註冊表、桌面／開始功能表捷徑、`ProgramData`、`LocalAppData`、`Program Files` 與 Scoop 尋找 Discord Phoenix，無需手動選取位置（亦可點右側 **選擇…** 指定自訂路徑）。
- **一鍵效能優化**：點擊視窗右下角的 **效能優化** 可自動安裝／啟用官方減負插件（阻擋遙測 `no-telemetry`、減少動畫重繪 `no-animations`、移除廣告與任務欄 `no-ads`）並安全清理 Discord 過期媒體快取與舊日誌；點擊 **疑難排解** 可自動修復常見異常。

---

## Discord 內操作

- **選背景圖片與調色盤（100% 在 Discord 設定內，清爽不佔聊天畫面！）**：
  - 直接打開 **使用者設定 → Ember 設定 → 外觀主題**，頂部工具列獨立分成兩顆按鈕：
    - **`上傳背景`**：點一下直接彈出 Windows 原生選圖視窗（PNG / JPG / BMP / `.theme.css`），選完立即套用、不需重開 Discord。
    - **`調色盤`**：直接開啟調色設定視窗（含原生 **2D 全彩彩虹「編輯色彩」**、顏色代碼輸入、`HSL` 微調與 4 條即時預覽滑桿）；亦可在聊天中輸入 **`/bg`** 或 **`/wallpaper`** 喚出。
  - 支援本機 **PNG / JPG / BMP** 圖片（自動依記憶體容量壓縮優化超大圖檔，8 GB 以下機型自動壓至 1920px 省下約 44% 顯存）與 **`.theme.css`** 主題檔。
  - 首次使用選圖／2D 調色盤原生元件時，Discord 會跳出原生安全確認，點一次 **Allow Native Code** 即可（開源原始碼見 [`native/ember-wallpaper/ember_wallpaper.cpp`](native/ember-wallpaper/ember_wallpaper.cpp)，由 GitHub Actions 公開編譯並以 SHA-256 鎖定）。
- **2D 全彩調色盤與頻道／介面框體**：
  - **`/bg` 浮動面板**：12 組常用快速配色、**「全彩調色盤」**（一鍵開啟原生 2D 彩虹光譜方框＋直立預覽色塊＋明暗度滑桿，拖曳即時同步 Discord 配色）、**「HSL 調色盤」**微調、**顏色代碼輸入（`#RRGGBB`、`#RGB`、`R,G,B`）**、**背景暗度**、**頻道與介面框透明度**、**邊緣微光**、**色調融合**與一鍵恢復原版。
  - **修復上游滑桿閃退**：內建修補底層 `phoenix.dll` v0.8.8 在 Discord Phoenix `2.0.102170+` 上呼叫 `hosted::slider::state_new` 漏傳參數導致開啟調色盤／滑桿設定即閃退的問題（繁中與英文雙語皆生效）。
- **插件商店與管理**：**使用者設定 → Ember 設定**（`一般設定` / `插件管理` / `外觀主題` / `插件商店` / `檢查更新`），右上角搜尋框同時支援**繁體中文與英文關鍵字**即時搜尋。

---

## 疑難排解（Troubleshooting）

### 1. Windows 顯示「已保護您的電腦」（SmartScreen）
因本專案為個人開源打包、未購買商業程式碼簽章，首次執行時 Windows Defender SmartScreen 可能會跳出提醒。請點擊 **其他資訊 → 仍要執行**（亦可比對 Release 頁面附上的 SHA-256 校驗碼，或依下方步驟自行編譯）。

### 2. 顯示「找不到 Discord Phoenix」或「偵測到舊版 Discord」
- Ember 僅支援 **Discord Phoenix（Rust 新版，資料夾為 `phoenix-2.0.xxxxxx`）**，不支援舊版 Electron Discord（`app-1.0.xxxx`；舊版請繼續使用 Vencord）。
- 若已安裝 Discord Phoenix 但在自訂磁碟／路徑，請點擊安裝器內的 **選擇…** 指向 `Discord` 或 `phoenix-2.0.xxxxxx` 資料夾。

### 3. 背景圖片沒有顯示，或點「上傳背景」提示需要權限
- **原生元件授權**：首次在 Discord 內點擊 **「上傳背景」** 或 **「全彩調色盤」** 時，才會跳出 **`Allow Native Code`** 確認視窗（不會在 Discord 啟動時亂跳）；點一次允許即可。若不小心按到取消或沒看到視窗，請**重開 Discord（或到 Ember 設定點「全部重載」）**後再點一次「上傳背景」即可重新授權。另外 `/bg` 的 HSL 滑桿、色碼輸入與 `Ember.exe` 的 **「上傳圖片…」** 不需要此權限也能直接使用。
- **缺少背景相依元件**：點擊安裝器右下角 **疑難排解**，Ember 會自動偵測並補裝缺少的 `desktop-themes.wasm`、`shader-background.wasm` 與 `ember-theme.js`。

### 4. Discord 自動更新或重開機後會失效嗎？
- **預設無損啟動模式（保留原廠簽章與 Krisp 降噪）**：Ember 不會改寫 `Discord.exe`，而是透過輕量啟動器 `EmberLauncher.exe` 串接桌面、開始功能表、工作列捷徑與開機啟動項目，因此**重開機與 Discord 官方自動更新版本資料夾後都會自動持續生效**，完全不需手動重套。
- **若取消勾選「保留原廠簽章與 Krisp 降噪」（改用相容直接寫入模式）**：一般重開機仍照常自動載入，但官方更新成全新版本資料夾時需再開啟 `Ember.exe` 點一次 **更新 / 修復**（約 3 秒），且因改寫主程式會移除簽章而使 Krisp 降噪退回標準模式。

### 5. 插件全部變成關閉狀態（安全模式）
若 Discord 連續 2 次異常閃退，底層引擎會自動進入安全模式暫停全部插件。點擊安裝器右下角 **疑難排解 → 自動修復** 或點擊 **修復**，即可清除鎖定並恢復正常。

### 6. 安裝時出現「檔案被佔用」或「網路連線失敗」
- **檔案被佔用／防毒攔截**：請從右下角系統匣完整結束 Discord，將 `Ember.exe`、`EmberLauncher.exe` 或 `phoenix.dll` 加入防毒白名單後重試；若 Discord 位於 `Program Files`，請右鍵以「系統管理員身分」執行 `Ember.exe`。
- **網路下載失敗**：安裝器內建自動重試與備援來源；若仍失敗，請確認 VPN、代理伺服器或防火牆未阻擋 `assets.sunbird.tools`、`plugins.sunbird.tools` 與 `github.com`。

### 7. 其他已知限制
- **工作列／捷徑**：若安裝後自己手動建立新的 Discord 捷徑，請從桌面／開始功能表原本的 Discord 捷徑啟動（或再點一次 `Ember.exe` → **更新 / 修復** 重新串接），即可確保走無損啟動器載入插件。
- **從舊版 `v2.3.x` 升級**：直接執行 `v2.4.0` 點一次 **更新 / 修復**，Ember 會自動將原本修補過的 `Discord.exe` 還原為官方原版並恢復 Krisp 降噪。

---

## 完整移除

執行 **`Ember.exe`** → 點擊 **移除**，即可完整還原原始 Discord 主程式（含官方數位簽章）、還原捷徑與開機啟動項目並清除插件與主題，不影響帳號登入。

---

## 自行編譯（Windows x64）

不需安裝 Visual Studio 或 .NET SDK，使用 Windows 內建的 .NET Framework 4.x 編譯器即可建置安裝器：

```powershell
powershell -ExecutionPolicy Bypass -File .\installer\build.ps1
```

內建選圖原生元件 `ember-wallpaper-windows-x86_64.dll` 由 [`.github/workflows/build-native.yml`](.github/workflows/build-native.yml) 使用官方 MSVC x64 環境自動編譯。

## 授權與致謝

- 插件底層核心引擎與官方插件生態系採用並致謝 [Sunbird](https://github.com/sunbird-tools/sunbird)（EUPL-1.2）。
- 本專案以 [EUPL-1.2](LICENSE) 授權發布。
