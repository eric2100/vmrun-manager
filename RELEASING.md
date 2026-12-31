# 發布 vmrun Manager

除非使用者明確指定「正式版」，一律使用 **Beta**。所有 GitHub Releases 均透過 `Publish.ps1` 建立。不要直接從 GitHub 網頁、API 或其他腳本另行發布。這是專案發布流程，GitHub 網站不會自動強制套用。

## 版本與編譯

在 `ReleasePlan.ps1` 設定下一個三段式版本號。預設為 Beta 1，同版再次發布時明確指定下一個序號，例如 `-BetaNumber 2`。已存在的標籤不會被覆寫。編譯、程式標題和發布標籤共用這份設定。

```powershell
.\Build.ps1
.\Publish.ps1
.\Publish.ps1 -BetaNumber 2
```

沒有 `-Publish` 時只預覽版號、檔名和發布類型，不會連線或發布。Beta 會標為 GitHub Pre-release，不列為 Latest。預設只檢查正式版。在「檢查更新」勾選「接收 Beta 版更新」後，手動與自動檢查都會納入 Beta。取消勾選不會降級。使用 Beta 的人也可在同版號的正式版推出後升級。

## 已獲授權的發布

確認 GitHub CLI 登入、來源已去識別化且提交至 main。腳本會重新編譯和測試，產生 EXE 與 SHA-256，並核對發布類型。只有使用者要求發布時才執行下列其中一行。

```powershell
# 預設 Beta 1
.\Publish.ps1 -Publish
# 同版本下一個 Beta
.\Publish.ps1 -BetaNumber 2 -Publish
# 僅限明確指定正式版
.\Publish.ps1 -Stable -Publish
```
