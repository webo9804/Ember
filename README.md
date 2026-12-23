# Ember

Discord Phoenix（Rust 版）的一鍵插件與主題安裝工具（支援**繁體中文 / English**）。
直接將插件引擎寫入 Discord 主程式，安裝完成後即可關閉安裝器，重開機或點原本的 Discord 圖示都會自動生效。

> 下載方式：前往右側 **[Releases](../../releases/latest)** 下載 **`Ember.exe`** 直接執行即可（Windows 10 / 11 x64，免額外安裝環境）。

---

## 快速開始

1. 下載並執行 **`Ember.exe`**，選擇語言（**繁體中文 / English**）。
2. （選用）若想自訂背景，可在 **背景與外觀** 選取圖片、配色、背景暗度與頻道／介面框體透明度。
3. 點擊 **安裝 / 更新**，完成後直接開啟原本的 Discord 即可。

- **預設不預裝多餘插件**：與一般原版相同，請自行在 Discord 內的 **使用者設定 → Ember 設定 → 插件商店** 挑選想安裝的插件。
- 若有於安裝器設定背景圖或勾選外觀調色盤，會自動啟用主題引擎與 `/bg` 調色盤；首次使用背景圖時，於 Discord 內點選一次 **Allow Native Code** 即會顯示。
- 日後 Discord 自動更新至新的 `phoenix-2.0.xxxxxx` 版本時，再執行一次 **`Ember.exe`** 點 **安裝 / 更新** 即可。

---

## Discord 內操作

- **插件與主題**：**使用者設定 → Ember 設定**（`一般設定` / `插件管理` / `外觀主題` / `插件商店` / `檢查更新`），所有插件與設定由使用者自行安裝與開關。
- **外觀調色盤（選用）**：有啟用背景或外觀調色盤時，可點上方工具列的**調色盤圖示**或輸入 **`/bg`** 即時調整配色、背景暗度與頻道／介面框體透明度。

---

## 注意事項

- **支援平台**：僅支援 Windows x64 上的 **Discord Phoenix**（Rust 新版）。若尚未取得 Phoenix 測試版，安裝器會提示找不到安裝路徑。
- **語音降噪**：因主程式寫入插件後會移除 Discord 官方數位簽章，內建 Krisp 降噪會自動改用「標準」降噪；移除 Ember 後即完全恢復原廠簽章與 Krisp。
- **插件商店搜尋**：商店與插件管理卡片已中文化，右上角搜尋框目前比對英文原名。
- **即時調色**：Discord 開著時，在 `Ember.exe` 修改顏色／背景會儲存並於下次重開生效；想即時邊拉邊看請使用 Discord 內的 `/bg` 或調色盤圖示。

---

## 完整移除

執行 **`Ember.exe`** → 點擊 **移除**，即可完整還原原始 Discord 主程式（含原廠數位簽章）並清除插件與主題，不影響帳號登入。

---

## 自行編譯（Windows x64）

不需安裝 Visual Studio 或 .NET SDK，使用 Windows 內建的 .NET Framework 4.x 編譯器即可建置：

```powershell
powershell -ExecutionPolicy Bypass -File .\installer\build.ps1
```

## 授權與致謝

- 插件底層核心引擎與官方插件生態系採用並致謝 [Sunbird](https://github.com/sunbird-tools/sunbird)（EUPL-1.2）。
- 本專案以 [EUPL-1.2](LICENSE) 授權發布。
