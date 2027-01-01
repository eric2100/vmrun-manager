[繁體中文](README.md) · [English](README.en.md) · [简体中文](README.zh-CN.md)

# vmrun 管理工具（流浪翰加強版）

**Windows 桌面工具，整合 VMware Workstation 的虛擬機操作、網路診斷與連接埠轉送。**

**正式版 · [直接下載 3.3.9 免安裝版 · Windows x64 · Vmrun339.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.9/Vmrun339.exe)**

[Vmrun339.exe.sha256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.9/Vmrun339.exe.sha256) · [GitHub Releases · v3.3.9](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.9)

**SHA-256** `ac52460f9e4c6338b1253b71fdcf74da5e9c23c588aa63d4c2954bd5d7c518cf`

## 3.3.10 Beta 2 · 測試版

**[下載免安裝 EXE · Windows x64 · Vmrun3310-beta.2.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.10-beta.2/Vmrun3310-beta.2.exe)** · [SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.10-beta.2/Vmrun3310-beta.2.exe.sha256) · [GitHub Pre-release](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.10-beta.2)

**SHA-256** `4a389315eb7d923bd3f5c1ec04195a33ab9453567570ad4743a7b040899ebd5c`

關閉管理視窗後，仍能追查哪個程式啟動了 `vmware.exe`。只需下載一支 EXE，不必另裝 Python 或架設通知服務。

1. 開啟視窗下方的 **背景監聽**。只想保留本機紀錄時，兩欄留白，按 **一鍵啟用監聽**。
2. 要接收 Telegram 私訊，先在 Telegram 對自己的機器人傳送 `/start`，填入 **Bot Token** 和數字 **Chat ID**，按 **測試通知**。收到訊息後按 **儲存設定**。首次使用請按 **一鍵啟用監聽**，再確認監聽與 **Telegram 私訊通知** 都已勾選。
3. **自動啟動背景監聽** 會透過 Windows 工作排程器執行。以系統管理員權限啟用時可隨開機啟動，一般帳號則在登入後啟動。**登入後開啟管理工具** 只控制主視窗，預設關閉。

![初次設定背景監聽與 Telegram](docs/images/monitor-setup-zh-TW.png)

**通知與紀錄**　預設只選原廠介面啟動。另可選 VM 程序啟動、程序結束、預覽失敗與恢復。程序事件反映 `vmware-vmx.exe` 的狀態，無法判斷客體是否正常關機。預覽通知需要管理視窗正在自動更新。關閉 Telegram 仍會保留最近 100 筆原廠介面呼叫，來源已結束時可能顯示 `unknown`。

**隱私與驗證**　啟用時會在 `%LOCALAPPDATA%\VmrunManager\Monitor` 建立背景程式。Bot Token 和 Chat ID 使用目前 Windows 帳號的 DPAPI 加密。通知可能包含電腦名稱、VM 名稱、程序名稱及 PID。下圖採用實際介面和示範紀錄，識別欄位留白。本版未簽章，請先核對下載檔的 SHA-256。

![深色模式下選擇通知項目並查看呼叫來源](docs/images/monitor-alerts-zh-TW.png)

## 3.3.9 · 正式版更新重點

- **背景啟動**　若 Windows 缺少 `SetDialogDpiChangeBehavior`，管理工具只提供背景啟動（`nogui`）。從桌面捷徑或直接開啟 VMX 仍可能叫起原廠介面。
- **自動預覽**　截圖逾時會清理該次擷取程序，並顯示逾時、未儲存密碼等原因。啟用自動更新後，會依原設定間隔重試。
- **追查啟動來源**　管理工具執行期間可記錄 `vmware.exe` 的啟動時間、父程序名稱和 PID，不記錄命令列或密碼。父程序已結束時，來源可能顯示為 `unknown`。

`%LOCALAPPDATA%\VmrunManager\gui-source.log`

```powershell
Get-FileHash .\Vmrun339.exe -Algorithm SHA256
```

## 3.3.9 · 正式版下載驗證

> [!WARNING]
> **Windows SmartScreen 可能顯示警告。** `Vmrun339.exe` 未經數位簽章，Windows 可能會將它列為無法辨識的應用程式。
>
> 手動下載後，請在下載資料夾開啟 PowerShell，執行 `Get-FileHash .\Vmrun339.exe -Algorithm SHA256`，並與上方 `Vmrun339.exe.sha256` 的第一欄比對。若不一致，請勿執行。

請先安裝 VMware Workstation。下載後直接執行 EXE，免解壓縮、免安裝管理工具。

## 升級至 3.3.9 正式版

**從 3.3.8 或 3.3.9 Beta 1 升級**　儲存編輯中的內容，關閉其他管理視窗。按右下角「檢查更新」，確認顯示 **3.3.9** 且沒有 Beta 字樣，再按「一鍵更新」。同一版號優先採用正式版，無需勾選 Beta 更新。

程式會下載並驗證新版，執行自測後只重啟管理工具，虛擬機繼續執行。一鍵更新沿用原檔名，請從視窗標題確認版本。若使用 3.3.6 或更舊版本，請手動下載頁首的 `Vmrun339.exe`。

請沿用同一個 Windows 帳號和 VMX 路徑，並將 EXE 放在可寫入的資料夾。升級會保留虛擬機清單、DPAPI 加密密碼、預覽間隔、VNC、外觀與更新偏好。一鍵更新會將原執行檔備份為 `.previous`。

預設在啟動時及每隔 24 小時檢查正式版。若曾勾選「接收 Beta 版更新」，升級後仍會收到後續 Beta 通知。只想接收正式版時，可在「檢查更新」取消勾選，已安裝的版本不會降級。

[3.3.8](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.8) · [3.3.9 Beta 1](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.9-beta.1)

## 3.3.8 更新重點

- **新版面**　深藍色側欄集中顯示虛擬機清單、執行狀態和常用工具。右側工作區可切換淺色或深色主題。
- **快速找虛擬機**　按 **Ctrl+F**，輸入部分 VMX 檔名。輸入時會保留完整清單和目前選取項目。按 **Enter** 跳到下一筆符合的虛擬機，按 **Esc** 清除搜尋並回到清單。
- **檢查與下載**　開啟更新視窗時，若背景正在查詢同一個更新頻道，視窗會沿用這次查詢。按視窗內的「檢查更新」可重新查詢。遇到暫時性網路錯誤時，查詢或下載最多自動重試一次。
- **安裝與故障排查**　更新前若預覽、狀態查詢或偵測仍在執行，最多等候 20 秒。新版自測最多等候 60 秒。若更新失敗，請記下畫面上的失敗階段、錯誤碼與紀錄編號。
- **一鍵更新**　只安裝對話框顯示的版本。將滑鼠移到版本提示上可查看 SHA-256。背景檢查即使找到其他版本，也不會改變這次選擇。
- **失敗回復**　新版在就緒前退出，或啟動超過 30 秒仍未就緒時，更新器會嘗試關閉這次啟動的管理工具，核對舊檔 SHA-256 後回復。若檔案被鎖定或驗證失敗，請依提示比對 EXE 和 `.previous`，只使用與舊版雜湊相符的檔案。無需關閉虛擬機。
- **虛擬機狀態**　執行清單不完整或資料夾仍有鎖定、掛起紀錄時，會阻擋需要關機的變更。讀取執行清單逾時，仍可從本機紀錄偵測虛擬機。
- **網路與檔案**　修改或刪除 VMware NAT 轉送規則前會重新核對所選網路及規則。開啟「檔案」時才在背景載入本機資料夾，客體檔名會保留前後空白。小視窗可捲動工作區。
- **磁碟與備份**　複製和驗證時會顯示進度與預估剩餘時間，可按「取消磁碟作業」。未完成的 `.partial` 資料夾可能仍占用空間，請勿使用其中的檔案。加密或 vTPM 虛擬機會註明僅驗證封存檔。

### 查看更新紀錄

按右下角的「檢查更新」→「更新紀錄」，可查看最近 8 份紀錄。有新版時，右下角的按鈕會顯示「一鍵更新」及版本號。

紀錄存放在 `%LOCALAPPDATA%\VmrunManager\UpdateLogs`，保留最近 32 份，每份上限 64 KiB。內容包含時間、版本、更新階段、耗時、重試次數及錯誤碼。程式不會自動上傳紀錄，也不會記錄密碼、私人檔案路徑或完整下載網址。回報問題時，請先檢查內容，再分享相關片段。

**從 Beta 5 一鍵升級** 可查看檢查版本、下載、驗證、自測、替換與啟動的紀錄。**從 3.3.7 一鍵升級** 則從 3.3.8 開始自測時才有紀錄。若在舊版檢查或下載時失敗，可能沒有這次升級的紀錄。

## 歷史版本與下載

### 3.3.7 · 前一個正式版

[Vmrun337.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.7/Vmrun337.exe) · [Vmrun337.exe.sha256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.7/Vmrun337.exe.sha256) · [GitHub Releases · v3.3.7](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.7)

SHA-256 · `Vmrun337.exe` · `56c11af7ca90453fc056df7e9e30ababc94a225a51bc4f9a9d366a0737154787`

3.3.7 開始支援自動檢查與一鍵更新，只接收正式版。

**更早版本** · [3.3.6 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.6/Vmrun336.exe?build=6072bc9) · [3.3.3 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.3/Vmrun333.exe) · [3.3.2 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.2/Vmrun332.exe) · [3.3.1 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.1/Vmrun331.exe) · [3.3 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.0/Vmrun33.exe) · [保留舊版 3.2 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.2.0/Vmrun32.exe)

### 3.3.8 Beta 測試歷程

**Beta 5** · 驗證從 Beta 4 一鍵升級時，各階段的紀錄能否串連。

[Vmrun338-beta.5.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.5/Vmrun338-beta.5.exe) · [SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.5/Vmrun338-beta.5.exe.sha256) · [GitHub Pre-release](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.8-beta.5)

**Beta 4** · 加入本機更新紀錄與暫時性網路錯誤重試。從更早版本升級到 Beta 4 時，紀錄從新版自測才開始。

[Vmrun338-beta.4.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.4/Vmrun338-beta.4.exe) · [SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.4/Vmrun338-beta.4.exe.sha256) · [GitHub Pre-release](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.8-beta.4)

**Beta 3** · 改良更新失敗回復、虛擬機狀態檢查、網路與檔案操作及磁碟備份。

[Vmrun338-beta.3.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.3/Vmrun338-beta.3.exe) · [SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.3/Vmrun338-beta.3.exe.sha256) · [GitHub Pre-release](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.8-beta.3)

下方畫面使用示範資料，未連線至實際虛擬機。

## 3.3.6 · 直接連進桌面，也能看開機畫面

選取虛擬機，按 **VNC 連線中心**。每台虛擬機可以分別記住直連位址、連接埠與預設連線方式。管理工具不儲存 VNC 密碼。

![VNC 連線中心的直連位址、Viewer 版本和傳檔確認](docs/images/vnc-0.png)

1. **UltraVNC 直連**　先在客體 Windows 安裝 UltraVNC Server、設定密碼並啟用傳檔。在連線中心輸入客體的區網或 Tailscale IPv4 和實際監聽埠，按「測試連線」，再按「儲存並連線」。也可以建立桌面捷徑。只允許信任的來源連入，避免對公網開放 VNC。
2. **雙向傳檔**　登入後按 Viewer 工具列的黃色資料夾。左邊是本機，右邊是客體。選取左側檔案按「傳送 >>」上傳，選取右側檔案按「<< 接收」下載。連線測試只檢查 VNC 回應，請在兩個方向都成功後再勾選傳檔確認。
3. **VMware 開機主控台**　要看開機或復原畫面時，按主控台右下角的「開機主控台」。需先設定 VMware 內建 VNC，這條連線可在客體服務啟動前使用，不支援 UltraVNC 傳檔。

**UltraVNC 服務修復**　在客體 Windows 內以系統管理員身分開啟「檢查這台電腦」。確認「備份並修復服務」後，工具會備份設定、重新啟動 UltraVNC，並視需要為指定的內網或 Tailscale IPv4 新增防火牆允許規則。現有連線會中斷。工具會提示可能允許其他來源的規則，並保留既有規則。請另行核對實際可連線的來源。

**畫面更新**　切換到執行中的虛擬機時，主控台會先擷取一次。預設每 5 秒更新，可輸入 1–300 秒後按 Enter。取消勾選可停止定時擷取，切換時仍會更新。最小化或切換分頁時暫停，自動記住設定。

**3.3.6 修正｜加密虛擬機自動預覽**　先在「開機密碼」記住該台虛擬機的解密密碼。切換到執行中的虛擬機及定時更新時，管理工具會透過 Windows DPAPI 讀取目前使用者為該台 VM 儲存的密碼。沒有可用的密碼時，背景預覽會略過擷取，不會跳出密碼視窗。未加密的 VM 不讀取密碼。

![Windows Lab 主控台的預覽區、UltraVNC 連線及開機主控台按鈕](docs/images/console-0.png)

截圖使用示範虛擬機及文件範例位址，請換成自己的設定。實測透過 Tailscale 直連，將 1 MiB 隨機檔案傳至客體桌面，再下載到空資料夾，兩份檔案的 SHA-256 相同。

### 其他傳檔方式

- **檔案**　在 VMware 主機上開啟兩側資料夾，將單一檔案拖到另一側，核對路徑後確認。需要 VMware Tools 與客體登入帳密。
- **共用**　查看 VMX 指向的主機資料夾。選取找不到的本機路徑後按「建立所選資料夾」。路徑存在不代表客體已有存取權。

## 3.3.2 自動移轉開機密碼

使用原本的 Windows 帳戶開啟新版。若 VMX 路徑不變，程式會在啟動、選取加密虛擬機或按「重新偵測」時尋找舊版紀錄。通過 Windows DPAPI 驗證後，只複製加密檔。舊檔保留，不覆蓋新版紀錄。到「開機密碼」確認是否顯示「此帳戶已記住密碼」。

- 僅移轉 VMware 虛擬機的解密密碼，不包含客體 Windows、VNC 或其他登入密碼。
- 更換帳戶、移動 VMX、舊檔損壞或有多份符合的舊檔時，請手動驗證。已修改的密碼也需重新輸入。
- 「清除已存密碼」會清除目前版本的紀錄並停止自動匯回。舊版仍保有原紀錄。請勿分享密碼檔。

**共用資料夾（Shared Folders）**　按 **Alt+7** 開啟「共用」，可新增、修改、移除、啟用或停用共用資料夾，並設定唯讀或可寫。客體內需有可用的 VMware Tools。

## 3.3.1 自動偵測與舊版清單匯入

開啟程式後，左側會保留目前清單，並在背景自動加入找到的虛擬機。剛新增或搬移虛擬機時，按 **重新偵測** 即可，不必重開管理工具。

- **執行中**　讀取 `vmrun -T ws list`，不啟動、關閉或修改虛擬機。
- **已關機**　讀取目前 Windows 使用者的 VMware `inventory.vmls` 與 `preferences.ini` 最近使用紀錄，也檢查「文件」下的 `Virtual Machines` 和 `My Virtual Machines` 及其下一層資料夾。
- **舊版升級**　合併 `%LOCALAPPDATA%\*-VMwareManager\machines.txt` 內仍存在的本機 VMX 路徑。原清單保持不變。更新現有清單前會留下 `machines.txt.bak`。

自動偵測以完整路徑去重，不掃描整顆硬碟或網路分享。清單內暫時離線的項目會保留。從清單移除的項目不會自動加回。自訂位置或要重新加入時，按 **Ctrl+O** 選擇 VMX。

## 有了 Workstation 和 vmrun，為什麼還要做這套工具？

在 Windows Server 2016 上，我曾遇到 Workstation 26H2 因找不到 `SetDialogDpiChangeBehavior` 而無法開啟主視窗。同一台主機上的 `vmrun` 卻仍能列出、啟動和管理虛擬機。這個落差催生了 vmrun Manager。

**這個專案沒有重造輪子。** 虛擬機仍由 VMware 執行。vmrun Manager 呼叫既有的 `vmrun` 和 `vmcli`，也透過 Windows 的 `netsh` 管理 PortProxy。它把原本分散在幾個工具裡的維運步驟放在同一個視窗，讓你能先看清楚現況，再決定要改哪裡。

### 3.3 替管理者省下哪些步驟？

- **原廠主視窗打不開時，仍有管理入口。** 只要 VMware 的底層服務和對應指令還能運作，就能列出虛擬機、在背景啟動，或正常關機。
- **從操作找到指令。** 按 **Ctrl+K** 搜尋 47 個指令的表單。用介面完成操作後，可從底部複製指令，作為排錯或撰寫腳本的起點。
- **開放連接埠前，先確認流量要送去哪裡。** 在同一個網路頁面查看虛擬機實際網卡模式與 IP，再分別檢查 VMware NAT 和 Windows PortProxy 規則。
- **切換網卡時，自動核對結果。** 在支援的環境中，工具會先備份 VMX，切換後重新讀取網卡狀態。若切換失敗，會嘗試復原並回報結果。

例如，主機的 TCP 18080 已顯示「監聽中」，客戶端卻連不上。這時可以直接比對客體目前的 IPv4 與轉送規則的目的位址。若 DHCP 已換發 IP，就能先找出指向舊位址的規則，避免再加一條重複的轉送。

## 3.3 新增磁碟管理與一鍵工具

### 磁碟管理 · Ctrl+Alt+D

先選磁碟，按「空間分析」比較虛擬容量和 VMDK 檔案大小。下圖的示範磁碟容量是 64 MiB，動態配置的檔案目前只占 0.06 MiB。**壓縮**可回收符合條件的空間，**擴充**則增加虛擬容量，之後仍須在客體內延伸分割區。

![磁碟管理頁面的磁碟選單、空間分析、擴充與轉檔按鈕](docs/images/disks-0.png)

可檢查磁碟鏈、重組或嘗試修復副本，也可轉成單檔或分割檔，搭配動態或預先配置。轉檔產生 `converted.vmdk`，不會自動改寫 VMX 的掛載設定。

### 一鍵工具 · Ctrl+Alt+U

| 你想做什麼 | 選擇的工具 |
| --- | --- |
| 查明虛擬機狀態 | **一鍵健檢**整理磁碟、快照、網卡和 VMware Tools 狀態。 |
| 找出連線問題 | **網路診斷**列出網卡、IP、閘道、VMnet8 轉送及 Windows PortProxy。客體 HTTPS 測試需另行登入。 |
| 減少磁碟檔案大小 | **一鍵瘦身**重組並壓縮副本內的動態磁碟，再檢查磁碟鏈。實際回收量依資料而定。 |
| 留存或搬移虛擬機 | **一鍵備份**和**一鍵搬家**都會建立並測試 7z 封存檔。搬家使用更高壓縮等級，外部 ISO 和主機網路設定需另行處理。 |

![一鍵工具頁面的健檢、網路診斷、磁碟瘦身、備份與搬家按鈕](docs/images/quick-0.png)

> [!IMPORTANT]
> 磁碟維護與封存前請正常關機，並在來源資料夾外選擇本機目的地。工具會複製整個資料夾並逐檔比對 SHA-256，保留來源及工作副本。請預留副本和輸出檔的空間，並檢查資料夾是否含私人檔案。
>
> 僅支援檔案集中在同一層的獨立虛擬機。偵測到快照時會禁止變更磁碟。加密或 vTPM 虛擬機僅能原樣備份資料夾，無法驗證加密磁碟鏈。封存測試通過後仍應在隔離環境試還原。

磁碟操作需有 VMware 的 `vmware-vdiskmanager.exe`，封存另需 `%ProgramFiles%\7-Zip\7z.exe`。

## 從快照開始

按 **Ctrl+K**，輸入 `snapshot`，就能找到列出、建立、刪除和還原快照的操作。想先確認現況，請選「列出快照」。底部可複製指令，**Ctrl+H** 可查看這次工作階段的紀錄。

![搜尋 snapshot 後列出的四種快照操作](docs/images/search-0.png)

## 連不上服務時，先看哪裡？

假設要把主機的 TCP 18080 轉到虛擬機的 8080。按 **Alt+4** 開啟網路，依序確認下列項目。

| 分頁 | 要確認的事 |
| --- | --- |
| 虛擬機網卡 | 確認實際連線模式、IPv4 和閘道來源。選「測試上網」可從 Windows 客體測試 HTTPS。 |
| VMware NAT 轉送 | 使用 VMware NAT 時，在對應的 VMnet 設定 TCP 或 UDP 規則。 |
| Windows PortProxy | 若改由 Windows 主機接收 TCP，指定監聽 IPv4、連接埠及目的地，例如 `192.0.2.10:18080 → 192.168.56.50:8080`。 |

同一個入口請選一種轉送方式。主機顯示「監聽中」時，仍要確認客體服務、防火牆和外部用戶端的連線結果。設定 NAT 或 PortProxy 轉送不會自動開放防火牆。

![網卡、VMware NAT 轉送與 Windows PortProxy 各自獨立](docs/images/network-0.png)

## 日常維運

- **電源與硬體**　支援背景啟動、暫停、繼續和正常關機。修改 CPU、核心數與記憶體前會檢查關機狀態，套用前備份 VMX。
- **網卡熱切換**　在支援的環境中，可切換 NAT、橋接和僅主機模式。切換會短暫斷線，請先保留其他管理管道。
- **客體操作**　傳送檔案、管理共用資料夾、列出程序與執行程式。部分操作需要 VMware Tools 和客體帳密。
- **VNC 與密碼**　可啟動 UltraVNC Viewer 連至本機回送位址。可選擇用目前 Windows 使用者的 DPAPI 記住虛擬機解密密碼。客體登入密碼另行輸入。
- **操作習慣**　預設繁體中文，另有英文、簡體中文與深淺色。按 **F1** 搜尋 23 組熱鍵，**Alt+1 至 Alt+0** 切換前十個分頁。

## 從原始碼執行

使用 64 位元 Windows、Windows PowerShell 5.1 和含 WPF、C# 編譯器的 .NET Framework 4.x。請先安裝 VMware Workstation，確認 `%ProgramFiles%\VMware\VMware Workstation` 內有 `vmrun.exe` 和 `vmcli.exe`。VNC 功能另需 `%ProgramFiles%\uvnc\UltraVNC\vncviewer.exe`。

```powershell
git clone https://github.com/eric2100/vmrun-manager.git
cd vmrun-manager
.\Build.ps1 -Stable
.\Vmrun339.exe
```

建置預設使用隔離的測試資料，包含磁碟安全檢查。若要用 VMware 磁碟工具和 7-Zip 測試暫存磁碟，請先在同一個 PowerShell 視窗設定 `$env:VMRUN_DISK_TESTS='1'` 再建置。這些測試無法確認實際虛擬機、網路或防火牆的行為。

啟動管理工具後，若未自動找到虛擬機，按 **Ctrl+O** 匯入既有的 `.vmx`。請先用測試機驗證相容性。程式設定仍保存在 `%LOCALAPPDATA%\VmrunManager`。

## 使用範圍與回報

工具在 VMware 主機上執行。VMware 開機主控台預設限本機，遠端存取需自行安排安全通道。PortProxy 僅支援 IPv4 TCP，修改可能需要系統管理員權限。「測試上網」會從客體連至 `https://example.com`。表單測試涵蓋 47 個指令，實際支援程度仍取決於 VMware 版本、主機與客體設定。

請在 [Issues](https://github.com/eric2100/vmrun-manager/issues) 提供 Windows、Workstation 和工具版本、重現步驟及預期與實際結果。分享指令、截圖或紀錄前，請移除帳密、主機名稱、IP、MAC 位址與私人路徑。

本專案由社群獨立開發。VMware Workstation 及 UltraVNC 需另行取得。
