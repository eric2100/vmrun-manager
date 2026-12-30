[繁體中文](README.md) · [English](README.en.md) · [简体中文](README.zh-CN.md)

# vmrun 管理工具（流浪翰加强版）

**Windows 桌面工具，集成 VMware Workstation 的虚拟机操作、网络诊断与端口转发。**

在 Windows Server 2016 上，我曾遇到 Workstation 26H2 因找不到 `SetDialogDpiChangeBehavior` 而无法打开主窗口。同一台主机上的 `vmrun` 却仍能列出、启动和管理虚拟机。这个落差催生了 vmrun Manager。

3.2 沿用已安装的 VMware 引擎，将 **47 个 vmrun 指令**整理成可搜索的表单。平常用鼠标操作，需要排错或写脚本时，就从窗口底部查看对应指令。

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

同一个入口请选一种转发方式。主机显示「正在监听」时，仍要确认客体服务、防火墙和外部用户端的连接结果。工具不会自动开放防火墙。

![网卡、VMware NAT 转发与 Windows PortProxy 各自独立](docs/images/network-2.png)

*两张图都是 3.2 实际操作画面。截图时使用空白清单，因此没有主机识别数据或客体 IP。*

## 日常运维

- **电源与硬件**　支持后台启动、暂停、继续和正常关机。修改 CPU、内核数与内存前会检查关机状态，应用前备份 VMX。
- **网卡热切换**　在支持的环境中，可切换 NAT、桥接和仅主机模式。切换会短暂断线，请先保留其他管理通道。
- **客体操作**　发送文件、管理共享文件夹、列出进程与运行程序。部分操作需要 VMware Tools 和客体账号和密码。
- **VNC 与密码**　可启动 UltraVNC Viewer 连至本机环回地址。可选择用目前 Windows 用户的 DPAPI 记住虚拟机解密密码。客体登录密码另行输入。
- **操作习惯**　默认繁体中文，另有英文、简体中文与深浅色。按 **F1** 搜索 20 组快捷键，**Alt+1 至 Alt+0** 切换十个选项卡。

## 从源代码运行

使用 64 位 Windows、Windows PowerShell 5.1 和含 WPF、C# 编译器的 .NET Framework 4.x。请先安装 VMware Workstation，确认 `%ProgramFiles%\VMware\VMware Workstation` 内有 `vmrun.exe` 和 `vmcli.exe`。VNC 功能另需 `%ProgramFiles%\uvnc\UltraVNC\vncviewer.exe`。

```powershell
git clone https://github.com/eric2100/vmrun-manager.git
cd vmrun-manager
.\Build.ps1
.\Vmrun32.exe
```

构建脚本会运行测试并生成单个 EXE。第一次打开按 **Ctrl+O** 导入既有的 `.vmx`，先用测试机验证兼容性。程序设置保存在 `%LOCALAPPDATA%\VmrunManager`。

## 使用范围与问题反馈

工具在 VMware 主机上运行。VNC 默认限本机，远程访问需自行安排安全通道。PortProxy 仅支持 IPv4 TCP，修改可能需要系统管理员权限。「测试上网」会从客体连至 `https://example.com`。表单测试涵盖 47 个指令，实际支持程度仍取决于 VMware 版本、主机与客体设置。

请在 [Issues](https://github.com/eric2100/vmrun-manager/issues) 提供 Windows、Workstation 和工具版本、重现步骤及预期与实际结果。分享指令、截图或记录前，请移除账号和密码、主机名称、IP、MAC 地址与私人路径。

本项目由社区独立开发。VMware Workstation 及 UltraVNC 需另行取得。
