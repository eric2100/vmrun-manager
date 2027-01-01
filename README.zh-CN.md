[繁體中文](README.md) · [English](README.en.md) · [简体中文](README.zh-CN.md)

# vmrun 管理工具（流浪翰加强版）

**Windows 桌面工具，集成 VMware Workstation 的虚拟机操作、网络诊断与端口转发。**

**正式版 · [直接下载 3.3.9 免安装版 · Windows x64 · Vmrun339.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.9/Vmrun339.exe)**

[Vmrun339.exe.sha256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.9/Vmrun339.exe.sha256) · [GitHub Releases · v3.3.9](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.9)

**SHA-256** `ac52460f9e4c6338b1253b71fdcf74da5e9c23c588aa63d4c2954bd5d7c518cf`

## 3.3.10 Beta 2 · 测试版

**[下载免安装 EXE · Windows x64 · Vmrun3310-beta.2.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.10-beta.2/Vmrun3310-beta.2.exe)** · [SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.10-beta.2/Vmrun3310-beta.2.exe.sha256) · [GitHub Pre-release](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.10-beta.2)

**SHA-256** `4a389315eb7d923bd3f5c1ec04195a33ab9453567570ad4743a7b040899ebd5c`

关闭管理窗口后，仍可追踪哪个程序启动了 `vmware.exe`。只需下载一个 EXE，无需另装 Python 或搭建通知服务。

1. 打开窗口下方的 **后台监听**。如果只需要本地记录，两栏留空，点击 **一键启用监听**。
2. 要接收 Telegram 私信，先向自己的机器人发送 `/start`，填写 **Bot Token** 和数字 **Chat ID**，点击 **测试通知**。收到消息后点击 **保存设置**。首次使用请点击 **一键启用监听**，再确认监听和 **Telegram 私信通知** 均已勾选。
3. **自动启动后台监听** 通过 Windows 任务计划程序运行。以管理员权限启用时可随开机启动，普通账号在登录后启动。**登录后打开管理工具** 单独控制主窗口，默认关闭。

![首次设置后台监听与 Telegram](docs/images/monitor-setup-zh-CN.png)

**通知与记录**　默认只选择原厂界面启动。也可选择 VM 进程启动、进程结束、预览失败和恢复。进程事件仅反映 `vmware-vmx.exe` 的状态，无法判断客户机是否正常关机。预览通知需要管理窗口正在自动刷新。关闭 Telegram 仍保留最近 100 条原厂界面调用记录，父进程已退出时可能显示 `unknown`。

**隐私与验证**　启用时会在 `%LOCALAPPDATA%\VmrunManager\Monitor` 创建后台程序。Bot Token 和 Chat ID 通过当前 Windows 账号的 DPAPI 加密。通知可能包含计算机名、虚拟机名、进程名和 PID。截图采用实际界面和示例记录，身份信息栏留空。本版未签名，请先核对下载文件的 SHA-256。

![深色模式下选择通知项目和查看调用来源](docs/images/monitor-alerts-zh-CN.png)

## 3.3.9 · 正式版更新重点

- **后台启动**　如果 Windows 缺少 `SetDialogDpiChangeBehavior`，管理工具只提供后台启动（`nogui`）。通过桌面快捷方式或直接打开 VMX 仍可能启动 VMware 原生界面。
- **自动预览**　截图超时后会清理本次截图进程，并显示超时、未保存密码等原因。启用自动刷新后，会按原有间隔重试。
- **追踪启动来源**　管理工具运行期间可记录 `vmware.exe` 的启动时间、父进程名和 PID，不记录命令行或密码。父进程已退出时，来源可能显示为 `unknown`。

`%LOCALAPPDATA%\VmrunManager\gui-source.log`

```powershell
Get-FileHash .\Vmrun339.exe -Algorithm SHA256
```

## 3.3.9 · 正式版下载验证

> [!WARNING]
> **Windows SmartScreen 可能会显示警告。** `Vmrun339.exe` 未经数字签名，Windows 可能会将它列为无法识别的应用。
>
> 手动下载后，请在下载目录中打开 PowerShell，执行 `Get-FileHash .\Vmrun339.exe -Algorithm SHA256`，并与上方 `Vmrun339.exe.sha256` 的第一列进行比对。如果不一致，请勿运行。

请先安装 VMware Workstation，下载后直接运行 EXE，无需解压或安装管理工具。

## 升级到 3.3.9 正式版

**从 3.3.8 或 3.3.9 Beta 1 升级**　保存编辑中的内容，关闭其他管理窗口。点击右下角的“检查更新”，确认显示 **3.3.9** 且没有 Beta 字样，再点击“一键更新”。相同版本号优先选择正式版，无需勾选 Beta 更新。

程序会下载并验证新版，完成自检后只重启管理工具，虚拟机继续运行。一键更新沿用原文件名，请通过窗口标题确认版本。如果使用 3.3.6 或更早版本，请手动下载页首的 `Vmrun339.exe`。

请使用原 Windows 账户并保持 VMX 路径不变，将 EXE 放在可写入的文件夹中。升级会保留虚拟机列表、DPAPI 加密密码、预览间隔、VNC、外观和更新偏好。一键更新会将原可执行文件备份为 `.previous`。

默认在启动时和每隔 24 小时检查正式版。如果曾勾选“接收 Beta 版更新”，升级后仍会收到后续 Beta 通知。若只想接收正式版，可在“检查更新”中取消勾选，已安装的版本不会降级。

[3.3.8](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.8) · [3.3.9 Beta 1](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.9-beta.1)

## 3.3.8 更新重点

- **新版布局**　深蓝色侧栏集中显示虚拟机列表、运行状态和常用工具。右侧工作区可切换浅色或深色主题。
- **快速查找虚拟机**　按 **Ctrl+F**，输入部分 VMX 文件名。输入时保留完整列表和当前选中项。按 **Enter** 跳到下一个匹配的虚拟机，按 **Esc** 清除搜索并返回列表。
- **检查与下载**　打开更新窗口时，如果后台正在查询同一更新通道，窗口会复用这次查询。点击窗口内的“检查更新”可重新查询。遇到临时网络错误时，查询或下载最多自动重试一次。
- **安装与故障排查**　更新前如果预览、状态查询或检测仍在运行，最多等待 20 秒。新版自检最多等待 60 秒。若更新失败，请记下窗口中显示的失败阶段、错误代码和记录编号。
- **一键更新**　只安装对话框显示的版本。将鼠标移到版本提示上可查看 SHA-256。即使后台检查发现其他版本，也不会改变本次选择。
- **失败恢复**　新版在就绪前退出，或启动超过 30 秒仍未就绪时，更新程序会尝试关闭本次启动的管理工具，核对旧文件的 SHA-256 后恢复。若文件被锁定或验证失败，请根据提示核对 EXE 和 `.previous`，只使用与旧版哈希值一致的文件。无需关闭虚拟机。
- **虚拟机状态**　运行列表不完整，或文件夹内仍有锁定、挂起记录时，会阻止需要关机的更改。读取运行列表超时后，仍可从本地记录检测虚拟机。
- **网络与文件**　修改或删除 VMware NAT 转发规则前会重新核对所选网络和规则。打开「文件」时才在后台加载本地文件夹，客户机文件名会保留首尾空格。小窗口可滚动查看工作区。
- **磁盘与备份**　复制和验证时会显示进度及预计剩余时间，可点击「取消磁盘任务」。未完成的 `.partial` 文件夹可能仍占用空间，请勿使用其中的文件。加密或 vTPM 虚拟机会注明仅验证压缩包。

### 查看更新记录

点击右下角的“检查更新”→“更新记录”，可查看最近 8 份记录。有新版时，右下角的按钮会显示“一键更新”和版本号。

记录保存在 `%LOCALAPPDATA%\VmrunManager\UpdateLogs`，保留最近 32 份，每份上限 64 KiB。内容包括时间、版本、更新阶段、耗时、重试次数和错误代码。程序不会自动上传记录，也不会记录密码、私人文件路径或完整下载网址。反馈问题时，请先检查内容，再分享相关片段。

**从 Beta 5 一键升级** 可查看版本检查、下载、验证、自检、替换和启动的记录。**从 3.3.7 一键升级** 则从 3.3.8 开始自检时才有记录。如果在旧版检查或下载时失败，可能没有本次升级的记录。

## 历史版本与下载

### 3.3.7 · 上一个正式版

[Vmrun337.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.7/Vmrun337.exe) · [Vmrun337.exe.sha256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.7/Vmrun337.exe.sha256) · [GitHub Releases · v3.3.7](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.7)

SHA-256 · `Vmrun337.exe` · `56c11af7ca90453fc056df7e9e30ababc94a225a51bc4f9a9d366a0737154787`

3.3.7 开始支持自动检查与一键更新，只接收正式版。

**更早版本** · [3.3.6 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.6/Vmrun336.exe?build=6072bc9) · [3.3.3 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.3/Vmrun333.exe) · [3.3.2 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.2/Vmrun332.exe) · [3.3.1 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.1/Vmrun331.exe) · [3.3 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.0/Vmrun33.exe) · [保留旧版 3.2 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.2.0/Vmrun32.exe)

### 3.3.8 Beta 测试历程

**Beta 5** · 验证从 Beta 4 一键升级时，各阶段的记录能否串联。

[Vmrun338-beta.5.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.5/Vmrun338-beta.5.exe) · [SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.5/Vmrun338-beta.5.exe.sha256) · [GitHub Pre-release](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.8-beta.5)

**Beta 4** · 加入本地更新记录和临时网络错误重试。从更早版本升级到 Beta 4 时，记录从新版自检才开始。

[Vmrun338-beta.4.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.4/Vmrun338-beta.4.exe) · [SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.4/Vmrun338-beta.4.exe.sha256) · [GitHub Pre-release](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.8-beta.4)

**Beta 3** · 改进更新失败恢复、虚拟机状态检查、网络与文件操作及磁盘备份。

[Vmrun338-beta.3.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.3/Vmrun338-beta.3.exe) · [SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.3/Vmrun338-beta.3.exe.sha256) · [GitHub Pre-release](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.8-beta.3)

下方截图使用示例数据，未连接实际虚拟机。

## 3.3.6 · 直连桌面与开机控制台

选择虚拟机，打开 **VNC 连接中心**。每台虚拟机都可以单独保存地址、端口和默认连接方式。管理工具不保存 VNC 密码。

![VNC 连接中心的直连地址、Viewer 版本和传输确认](docs/images/vnc-2.png)

1. **UltraVNC 直连**　在客户机 Windows 中安装 UltraVNC Server、设置密码并启用文件传输。输入客户机的局域网或 Tailscale IPv4 地址及实际监听端口，点击「测试连接」，再点「保存并连接」。也可创建桌面快捷方式。仅允许可信来源连接，避免将 VNC 暴露在公网。
2. **双向传输**　登录后点击 Viewer 工具栏上的黄色文件夹。左侧是本机，右侧是客户机。选择左侧文件点「发送 >>」上传，选择右侧文件点「<< 接收」下载。连接测试只检查 VNC 响应，两个方向都测试成功后再勾选传输确认。
3. **VMware 开机控制台**　查看启动或恢复画面时，点击右下角的「开机控制台」。需先设置 VMware 内置 VNC。客户机服务尚未启动时也可使用这条连接，不支持 UltraVNC 文件传输。

**UltraVNC 服务修复**　在客户机 Windows 内以管理员身份打开「检查这台电脑」。确认「备份并修复服务」后，工具会备份配置、重新启动 UltraVNC，并按需为指定的内网或 Tailscale IPv4 添加防火墙允许规则。现有连接会中断。工具会提示可能允许其他来源的规则，并保留现有规则。请另行核对实际可连接的来源。

**画面刷新**　切换到运行中的虚拟机时，控制台先抓取一次画面。默认每 5 秒刷新，可输入 1–300 秒后按 Enter。取消勾选可停止定时刷新，切换时仍会更新。最小化或切换选项卡时暂停，自动保存设置。

**3.3.6 修正｜加密虚拟机自动预览**　在「开机密码」中记住该虚拟机的解密密码。切换到运行中的虚拟机及定时刷新时，管理工具会通过 Windows DPAPI 读取当前用户为该虚拟机保存的密码。没有可用密码时，后台预览会跳过本次抓图，不弹出密码窗口。未加密的虚拟机不会读取密码。

![Windows Lab 控制台的预览区、UltraVNC 连接和开机控制台按钮](docs/images/console-2.png)

截图使用示例虚拟机和文档示例地址，请替换为自己的设置。实际通过 Tailscale 直连，将 1 MiB 随机文件上传到客户机桌面，再下载到空文件夹，两份文件的 SHA-256 相同。

### 其他文件传输方式

- **文件**　在 VMware 主机上打开两侧目录，拖动单个文件到另一侧，核对路径后确认。需要 VMware Tools 和客户机登录凭据。
- **共享文件夹**　检查 VMX 指向的主机目录，选中缺失的本地路径，点击「创建所选文件夹」。路径存在不代表客户机已有访问权限。

## 3.3.2 自动迁移开机密码

请使用原来的 Windows 账户打开新版，并保持 VMX 路径不变。启动程序、选择加密虚拟机或点击「重新检测」时，程序会查找旧版记录。通过 Windows DPAPI 验证后，只复制加密文件。旧文件保留，不覆盖新版记录。可在「开机密码」查看保存状态。

- 仅迁移 VMware 虚拟机的解密密码，不涉及客户机 Windows 或 VNC 登录密码。
- 更换账户、移动 VMX、修改密码、旧文件损坏或存在多个匹配文件时，需要手动验证。
- 清除已保存的密码后，新版不会再自动导入该记录。旧版仍保留原记录。请勿分享密码文件。

**共享文件夹（Shared Folders）**　按 **Alt+7** 可以添加、修改、移除、启用或停用共享文件夹，设置只读或可写权限。客户机内需要可用的 VMware Tools。

## 3.3.1 自动检测与旧版列表导入

启动后，左侧会保留现有列表，并在后台自动加入找到的虚拟机。新增或移动虚拟机后，点击 **重新检测** 即可，无需重启管理工具。

- **运行中的虚拟机**　通过 `vmrun -T ws list` 读取，不会启动、关闭或修改虚拟机。
- **已关机的虚拟机**　读取当前 Windows 用户的 VMware `inventory.vmls` 和 `preferences.ini` 最近使用记录，同时检查「文档」下的 `Virtual Machines` 和 `My Virtual Machines` 及其下一级目录。
- **旧版升级**　合并 `%LOCALAPPDATA%\*-VMwareManager\machines.txt` 中仍然存在的本地 VMX 路径。原列表保持不变。修改现有列表前会备份为 `machines.txt.bak`。

自动检测按完整路径去重，不扫描整个硬盘或网络共享。暂时离线的项目会保留。手动移除的项目不会自动加回。自定义路径或重新添加时，按 **Ctrl+O** 选择 VMX。

## 已经有了 Workstation 和 vmrun，为什么还要做这个工具？

在 Windows Server 2016 上，我曾遇到 Workstation 26H2 因找不到 `SetDialogDpiChangeBehavior` 而无法打开主窗口。同一台主机上的 `vmrun` 却仍能列出、启动和管理虚拟机。这个落差催生了 vmrun Manager。

**这个项目没有重复造轮子。** 虚拟机仍由 VMware 运行。vmrun Manager 调用现有的 `vmrun` 和 `vmcli`，还通过 Windows 的 `netsh` 管理 PortProxy。它把分散在多个工具里的运维步骤集中到一个窗口，方便你先查明现状，再决定改哪项设置。

### 3.3 能帮管理员省去哪些步骤？

- **原厂主窗口打不开时，仍有管理入口。** 只要 VMware 的底层服务和相应命令仍然可用，就能列出虚拟机、在后台启动或正常关机。
- **从操作找到命令。** 按 **Ctrl+K** 搜索 47 个命令对应的表单。完成操作后，可以从窗口底部复制命令，用于排查问题或编写脚本。
- **开放端口前，先确认流量发往哪里。** 在同一个网络页面查看虚拟机的实际网卡模式和 IP，再分别检查 VMware NAT 和 Windows PortProxy 规则。
- **切换网卡时，自动核对结果。** 在支持的环境中，工具会先备份 VMX，切换后重新读取网卡状态。如果切换失败，会尝试回滚并报告结果。

例如，主机的 TCP 18080 已显示「正在监听」，客户端却连不上。此时可以直接对比虚拟机当前的 IPv4 和转发规则的目标地址。如果 DHCP 重新分配了 IP，就能先找出指向旧地址的规则，避免再添加一条重复的转发规则。

## 3.3 新增磁盘管理和一键工具

### 磁盘管理 · Ctrl+Alt+D

选中磁盘后，点击「空间分析」对比虚拟容量与 VMDK 文件大小。下图的示例磁盘容量为 64 MiB，动态分配的文件目前仅占 0.06 MiB。**压缩磁盘**可以回收符合条件的空间。**扩容**会增加虚拟容量，之后还需要在客户机内扩展分区。

![磁盘管理页面的磁盘选择、空间分析、扩容和格式转换按钮](docs/images/disks-2.png)

可以检查磁盘链、整理碎片或尝试修复副本。转换格式时可以选择单文件或拆分文件，以及动态分配或预分配。转换后生成 `converted.vmdk`，不会自动修改 VMX 的挂载设置。

### 一键工具 · Ctrl+Alt+U

| 目标 | 选择的工具 |
| --- | --- |
| 查看虚拟机状态 | **一键检查**汇总磁盘、快照、网卡和 VMware Tools 状态。 |
| 排查连接问题 | **网络诊断**列出网卡、IP、网关、VMnet8 转发和 Windows PortProxy。客户机 HTTPS 测试需要单独登录。 |
| 减少磁盘占用 | **一键瘦身**对副本中的动态磁盘整理碎片并压缩，再检查磁盘链。实际回收量取决于磁盘内容。 |
| 备份或迁移虚拟机 | **一键备份**和**一键迁移**都会创建并测试 7z 压缩包。迁移采用更高的压缩等级，外部 ISO 和主机网络设置需要单独处理。 |

![一键工具页面的健康检查、网络诊断、磁盘优化、备份和迁移按钮](docs/images/quick-2.png)

> [!IMPORTANT]
> 磁盘维护和备份前请正常关机，并在源目录之外选择本地目标目录。工具会复制整个目录，逐个文件核对 SHA-256，保留原件和工作副本。请为副本和输出文件预留空间，并检查目录中是否包含私人文件。
>
> 仅支持文件集中在同一层目录的独立虚拟机。检测到快照时会禁止修改磁盘。加密或带 vTPM 的虚拟机仅支持原样备份目录，无法验证加密磁盘链。压缩包通过测试后，仍建议在隔离环境试还原。

磁盘操作需要 VMware 的 `vmware-vdiskmanager.exe`，备份和迁移还需要 `%ProgramFiles%\7-Zip\7z.exe`。

## 从快照开始

按 **Ctrl+K**，输入 `snapshot`，就能找到列出、创建、删除和还原快照的操作。想先确认当前状态，请选「列出快照」。底部可复制指令，**Ctrl+H** 可查看这次会话的记录。

![搜索 snapshot 后列出的四种快照操作](docs/images/search-2.png)

## 连不上服务时，先看哪里？

假设要把主机的 TCP 18080 转到虚拟机的 8080。按 **Alt+4** 打开网络，依次确认下列项目。

| 选项卡 | 要确认的事 |
| --- | --- |
| 虚拟机网卡 | 确认实际连接模式、IPv4 和网关来源。选「测试上网」可从 Windows 客体测试 HTTPS。 |
| VMware NAT 转发 | 使用 VMware NAT 时，在对应的 VMnet 设置 TCP 或 UDP 规则。 |
| Windows PortProxy | 若改由 Windows 主机接收 TCP，指定监听 IPv4、端口及目的地，例如 `192.0.2.10:18080 → 192.168.56.50:8080`。 |

同一个入口请选择一种转发方式。主机显示「正在监听」时，仍要确认客户机服务、防火墙和外部客户端的连接结果。设置 NAT 或 PortProxy 转发不会自动开放防火墙。

![网卡、VMware NAT 转发与 Windows PortProxy 各自独立](docs/images/network-2.png)

## 日常运维

- **电源与硬件**　支持后台启动、暂停、继续和正常关机。修改 CPU、内核数与内存前会检查关机状态，应用前备份 VMX。
- **网卡热切换**　在支持的环境中，可切换 NAT、桥接和仅主机模式。切换会短暂断线，请先保留其他管理通道。
- **客体操作**　发送文件、管理共享文件夹、列出进程与运行程序。部分操作需要 VMware Tools 和客体账号和密码。
- **VNC 与密码**　可启动 UltraVNC Viewer 连至本机环回地址。可选择用目前 Windows 用户的 DPAPI 记住虚拟机解密密码。客体登录密码另行输入。
- **操作习惯**　默认繁体中文，另有英文、简体中文与深浅色。按 **F1** 搜索 23 组快捷键，**Alt+1 至 Alt+0** 切换前十个选项卡。

## 从源代码运行

使用 64 位 Windows、Windows PowerShell 5.1 和含 WPF、C# 编译器的 .NET Framework 4.x。请先安装 VMware Workstation，确认 `%ProgramFiles%\VMware\VMware Workstation` 内有 `vmrun.exe` 和 `vmcli.exe`。VNC 功能另需 `%ProgramFiles%\uvnc\UltraVNC\vncviewer.exe`。

```powershell
git clone https://github.com/eric2100/vmrun-manager.git
cd vmrun-manager
.\Build.ps1 -Stable
.\Vmrun339.exe
```

构建默认使用隔离的测试数据，包括磁盘安全检查。如需用 VMware 磁盘工具和 7-Zip 测试临时磁盘，请先在同一 PowerShell 窗口设置 `$env:VMRUN_DISK_TESTS='1'` 再构建。这些测试无法确认实际虚拟机、网络或防火墙的行为。

启动管理工具后，若未自动找到虚拟机，请按 **Ctrl+O** 导入现有的 `.vmx`。请先用测试机验证兼容性。程序设置仍保存在 `%LOCALAPPDATA%\VmrunManager`。

## 使用范围与问题反馈

工具在 VMware 主机上运行。VMware 开机控制台默认限本机，远程访问需自行安排安全通道。PortProxy 仅支持 IPv4 TCP，修改可能需要系统管理员权限。「测试上网」会从客体连至 `https://example.com`。表单测试涵盖 47 个指令，实际支持程度仍取决于 VMware 版本、主机与客体设置。

请在 [Issues](https://github.com/eric2100/vmrun-manager/issues) 提供 Windows、Workstation 和工具版本、重现步骤及预期与实际结果。分享指令、截图或记录前，请移除账号和密码、主机名称、IP、MAC 地址与私人路径。

本项目由社区独立开发。VMware Workstation 及 UltraVNC 需另行取得。
