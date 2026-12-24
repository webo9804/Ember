# Ember

Discord Phoenix（Rust 版）的一鍵插件與主題安裝工具（支援**繁體中文 / English**）。
直接將插件引擎寫入 Discord 主程式，安裝完成後即可關閉安裝器，重開機或點原本的 Discord 圖示都會自動生效。

> 下載方式：前往右側 **[Releases](../../releases/latest)** 下載 **`Ember.exe`** 直接執行即可（Windows 10 / 11 x64，單檔免安裝其他環境）。

---

## 快速開始

1. 下載並執行 **`Ember.exe`**，選擇語言（**繁體中文 / English**）。
2. （選用）若想自訂背景，可在 **背景與外觀** 選取圖片、配色、背景暗度與頻道／介面框體透明度（套用時若缺少背景相依插件會**自動補裝**）。
3. 點擊 **安裝 / 更新**，完成後直接開啟原本的 Discord 即可。

- **預設不預裝多餘插件**：與一般原版相同，請自行在 Discord 內的 **使用者設定 → Ember 設定 → 插件商店** 挑選想安裝的插件。
- 若 Discord 安裝在非預設路徑，可點擊上方卡片右側的 **手動選擇…** 指定安裝資料夾。
- 遇到任何問題時，點擊視窗右下角的 **疑難排解** 即可一鍵檢查並自動修復常見異常。

---

## Discord 內操作

- **插件與主題**：**使用者設定 → Ember 設定**（`一般設定` / `插件管理` / `外觀主題` / `插件商店` / `檢查更新`），所有插件與設定由使用者自行安裝與開關。
- **外觀調色盤（選用）**：有啟用背景或外觀調色盤時，可點上方工具列的**調色盤圖示**或輸入 **`/bg`** 即時調整配色、背景暗度與頻道／介面框體透明度。

---

## 疑難排解（Troubleshooting）

### 1. Windows 顯示「已保護您的電腦」（SmartScreen）
因本專案為個人開源打包、未購買商業程式碼簽章，首次執行時 Windows Defender SmartScreen 可能會跳出提醒。請點擊 **其他資訊 → 仍要執行**（亦可比對 Release 頁面附上的 SHA-256 校驗碼，或依下方步驟自行編譯）。

### 2. 顯示「找不到 Discord Phoenix」或「偵測到舊版 Discord」
- Ember 僅支援 **Discord Phoenix（Rust 新版，資料夾為 `phoenix-2.0.xxxxxx`）**，不支援舊版 Electron Discord（`app-1.0.xxxx`；舊版請繼續使用 Vencord）。
- 若已安裝 Discord Phoenix 但在自訂磁碟／路徑，請點擊安裝器內的 **手動選擇…** 指向 `Discord` 或 `phoenix-2.0.xxxxxx` 資料夾。

### 3. 背景圖片沒有顯示，或輸入 `/bg` 沒反應
- **首次使用背景圖**：開啟 Discord 後須點選一次 **Allow Native Code** 提示，背景渲染引擎才會啟動。
- **缺少背景相依元件**：點擊安裝器右下角 **疑難排解**（或直接點一次 **儲存外觀**），Ember 會自動偵測並補裝缺少的 `desktop-themes.wasm`、`shader-background.wasm` 與 `ember-theme.js`，重開 Discord 即可顯示。

### 4. Discord 自動更新或重開機後會失效嗎？
Ember 內建**更新與重開機自動防護（`EmberAuto.exe`）**，會自動將引擎安全快取於 `sunbird\cache\`（Discord 更新不會刪除該目錄），並在開機啟動或點擊 Discord 圖示時偵測新版 `phoenix-2.0.xxxxxx` 資料夾、於約 `0.1 秒`內離線自動重新套用，不需每次手動重裝。
若 Discord 恰好在「執行中」背景更新並自行重啟，只需關閉再重開一次 Discord（或點擊一次 `Ember.exe` 的 **疑難排解**）即會立即自動恢復。

### 5. 插件全部變成關閉狀態（安全模式）
若 Discord 連續 2 次異常閃退，底層引擎會自動進入安全模式暫停全部插件。點擊安裝器右下角 **疑難排解 → 自動修復** 或點擊 **修復**，即可清除鎖定並恢復正常。

### 6. 安裝時出現「檔案被佔用」或「網路連線失敗」
- **檔案被佔用／防毒攔截**：請從右下角系統匣完整結束 Discord，將 `Ember.exe` 或 `phoenix.dll` 加入防毒白名單後重試；若 Discord 位於 `Program Files`，請右鍵以「系統管理員身分」執行 `Ember.exe`。
- **網路下載失敗**：安裝器內建自動重試與備援來源；若仍失敗，請確認 VPN、代理伺服器或防火牆未阻擋 `assets.sunbird.tools`、`plugins.sunbird.tools` 與 `github.com`。

### 7. 其他已知限制
- **語音降噪**：因主程式寫入插件後會移除 Discord 官方數位簽章，內建 Krisp 降噪會自動改用「標準」降噪；執行「移除」後即完整恢復原廠簽章與 Krisp。
- **插件商店搜尋**：商店與插件管理卡片已中文化，右上角搜尋框目前比對英文原名。
- **即時調色**：Discord 開著時，在 `Ember.exe` 修改顏色／背景會儲存並於下次重開生效；想即時邊拉邊看請使用 Discord 內的 `/bg` 或調色盤圖示。

---

## 完整移除

執行 **`Ember.exe`** → 點擊 **移除**，即可完整還原原始 Discord 主程式（含官方數位簽章）並清除插件與主題，不影響帳號登入。

---

## 自行編譯（Windows x64）

不需安裝 Visual Studio 或 .NET SDK，使用 Windows 內建的 .NET Framework 4.x 編譯器即可建置：

```powershell
powershell -ExecutionPolicy Bypass -File .\installer\build.ps1
```

## 授權與致謝

- 插件底層核心引擎與官方插件生態系採用並致謝 [Sunbird](https://github.com/sunbird-tools/sunbird)（EUPL-1.2）。
- 本專案以 [EUPL-1.2](LICENSE) 授權發布。
