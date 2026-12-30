[繁體中文](README.md) · [English](README.en.md) · [简体中文](README.zh-CN.md)

# vmrun Manager · Langhan Edition

**A Windows desktop tool for managing VMware Workstation VMs, diagnosing connectivity and configuring port forwarding.**

**[Download 3.2 portable · Windows x64 · Vmrun32.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.2.0/Vmrun32.exe)**

> [!WARNING]
> **Windows SmartScreen may show a warning.** This project does not currently use a free code-signing service. Version 3.2 of `Vmrun32.exe` is unsigned, so Windows may flag it as an unrecognized app when you download or first run it.
>
> Before running the app, open PowerShell in the download folder, run `Get-FileHash .\Vmrun32.exe -Algorithm SHA256`, and compare the result with the SHA-256 published on [GitHub Releases](https://github.com/eric2100/vmrun-manager/releases/tag/v3.2.0). If the values differ, do not run the file.

Install VMware Workstation first, then run the downloaded EXE directly. No setup or extraction required.

## With Workstation and vmrun already available, is this reinventing the wheel?

On a Windows Server 2016 host, the Workstation 26H2 window failed to open because `SetDialogDpiChangeBehavior` was unavailable. On the same machine, `vmrun` could still list and start VMs. That gap is why I built vmrun Manager.

**VMware still runs the VMs.** vmrun Manager calls the existing `vmrun` and `vmcli` tools and uses Windows `netsh` to manage PortProxy. Its contribution is bringing the steps of a maintenance task into one window so you can inspect the current state before deciding what to change.

### What does 3.2 save an operator from doing manually?

- **Manage VMs when the Workstation window will not open.** As long as the underlying VMware services and relevant commands still work, you can list VMs, start them in the background and shut them down gracefully.
- **Find a command by task.** Press **Ctrl+K** to search forms for 47 commands. Copy the underlying command from the bottom bar as a starting point for troubleshooting or scripting.
- **Trace traffic before opening a port.** Check the live adapter mode and guest IP, then inspect VMware NAT and Windows PortProxy rules in separate tabs on the same Network page.
- **Verify a live adapter change.** On supported systems, the tool backs up the VMX and reads the adapter state again after switching. If the switch fails, it attempts to restore the previous state and reports the result.

For example, TCP port 18080 is listening on the host, but clients cannot connect. Compare the current guest IPv4 address with the destination in the forwarding rule. If DHCP assigned a new address, you can spot the stale destination before adding a duplicate rule.

## Find a snapshot operation

Press **Ctrl+K** and type `snapshot` to find the four actions for listing, taking, deleting and restoring snapshots. Start with **List snapshots** to inspect the current state. Copy the command from the bottom bar or use **Ctrl+H** to review this session's history.

![Searching for snapshot returns four actions](docs/images/search-1.png)

## Trace a connection from host to guest

Suppose a client should reach guest TCP port 8080 through port 18080 on the host. Press **Alt+4** to open Network.

| Tab | What to check |
| --- | --- |
| VM adapter | Check the live mode, IPv4 address and gateway source. Test internet runs an HTTPS check inside a Windows guest. |
| VMware NAT | For a VMware NAT network, configure a TCP or UDP rule on the corresponding VMnet. |
| Windows PortProxy | To have Windows listen for TCP instead, set the IPv4 listener and destination, for example `192.0.2.10:18080 → 192.168.56.50:8080`. |

Choose one forwarding method per listener. A listening socket alone cannot confirm end-to-end access. Check the guest service and firewalls, then test from a client. The tool leaves firewall rules unchanged.

![Separate controls for the adapter, VMware NAT and Windows PortProxy](docs/images/network-1.png)

*Both screenshots show the running 3.2 application with an empty inventory to keep host and guest details private.*

## Daily operations

- **Power and hardware** — Start in the background, pause, resume or shut down gracefully. The tool checks that the VM is offline and backs up the VMX before applying CPU, core or RAM changes.
- **Live network switching** — Switch between NAT, bridged and host-only on supported systems. Expect a brief disconnect and keep a separate management path available.
- **Guest operations** — Transfer files, manage shares, list processes and launch programs. Some actions require VMware Tools and guest credentials.
- **VNC and credentials** — Launch UltraVNC Viewer against a loopback listener. Optionally remember the VM encryption password using Windows DPAPI under the current user. Guest credentials are separate.
- **Keyboard and appearance** — Traditional Chinese is the default. English, Simplified Chinese and light and dark themes are available. Press **F1** to search 20 shortcuts or **Alt+1 through Alt+0** to switch between ten tabs.

## Build and run

Use 64-bit Windows, Windows PowerShell 5.1 and .NET Framework 4.x with WPF and the C# compiler. Install VMware Workstation and check for `vmrun.exe` and `vmcli.exe` in `%ProgramFiles%\VMware\VMware Workstation`. VNC also requires `%ProgramFiles%\uvnc\UltraVNC\vncviewer.exe`.

```powershell
git clone https://github.com/eric2100/vmrun-manager.git
cd vmrun-manager
.\Build.ps1
.\Vmrun32.exe
```

The build runs tests and produces a single executable. Press **Ctrl+O** to import an existing `.vmx`. Check compatibility on a test VM first. Settings live in `%LOCALAPPDATA%\VmrunManager`.

## Scope and issue reports

Run the application on the VMware host. VNC defaults to loopback. Arrange a secure tunnel separately for remote access. PortProxy supports IPv4 TCP only and changes may require elevation. The optional internet test contacts `https://example.com` from the guest. Form tests cover all 47 commands. Runtime support varies by Workstation version and host and guest configuration.

When [reporting an issue](https://github.com/eric2100/vmrun-manager/issues), include Windows, Workstation and app versions, steps to reproduce, expected behavior and actual results. Remove credentials, hostnames, IP and MAC addresses and private paths from commands, logs and screenshots.

This is an independent community project. VMware Workstation and UltraVNC are distributed separately.
