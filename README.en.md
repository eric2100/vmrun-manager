[繁體中文](README.md) · [English](README.en.md) · [简体中文](README.zh-CN.md)

# vmrun Manager · Langhan Edition

**A Windows desktop tool for managing VMware Workstation VMs, diagnosing connectivity and configuring port forwarding.**

**Stable · [Download 3.3.7 portable · Windows x64 · Vmrun337.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.7/Vmrun337.exe)**

[3.3.7 · SHA-256](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.7) · [3.3.6 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.6/Vmrun336.exe?build=6072bc9) · [3.3.3 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.3/Vmrun333.exe) · [3.3.2 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.2/Vmrun332.exe) · [3.3.1 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.1/Vmrun331.exe) · [3.3 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.0/Vmrun33.exe) · [Previous release 3.2 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.2.0/Vmrun32.exe)

[SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.7/Vmrun337.exe.sha256)

`56c11af7ca90453fc056df7e9e30ababc94a225a51bc4f9a9d366a0737154787`

> [!WARNING]
> **Windows SmartScreen may show a warning.** This project does not currently use a free code-signing service. Version 3.3.7 of `Vmrun337.exe` is unsigned, so Windows may flag it as an unrecognized app when you download or first run it.
>
> Before running the app, open PowerShell in the download folder, run `Get-FileHash .\Vmrun337.exe -Algorithm SHA256`, and compare the result with the SHA-256 published on [GitHub Releases](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.7). If the values differ, do not run the file.

Install VMware Workstation first, then run the downloaded EXE directly. No setup or extraction required.

## 3.3.8 Beta 1 · Pre-release

[Vmrun338-beta.1.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.1/Vmrun338-beta.1.exe) · [SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.1/Vmrun338-beta.1.exe.sha256) · [GitHub Pre-release](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.8-beta.1)

3.3.7 checks for stable releases only. For your first Beta, download it manually, verify the SHA-256 digest and run it under the same Windows account. Both executables are unsigned.

**Include Beta updates** is off by default. Open **Check for updates** at the bottom right to opt in. Both manual and automatic checks then include Beta releases. The manager remembers your choice and waits for you to select **Update now** before installing.

A stable release takes priority over a Beta with the same version number. Opting out does not downgrade or uninstall the current build. This release also removes the duplicate arrow on the UltraVNC and VMware connection buttons.

## 3.3.7 · Stable · Check for updates and install in one click

Download the EXE above once if you are upgrading from an earlier version. Starting with 3.3.7, the manager checks GitHub for stable releases on startup and every 24 hours. Use **Check for updates** at the bottom right to check manually or turn off automatic checks.

Save any edits and close other manager windows. Select **Update now** to download the new EXE from this project, verify its GitHub SHA-256 digest, assembly name and version, and run its self-test. Only the manager restarts. Running VMs stay online.

Keep the same Windows account and VMX paths. Your library, DPAPI-protected passwords, preview interval, VNC and appearance settings stay in place. Use a writable folder. The old executable is retained as `.previous`. If the new app exits before it signals readiness, the updater attempts to restore the old version.

## 3.3.6 · Desktop access and the boot console

Select a VM and open **VNC connections**. Each VM keeps its own address, port and preferred connection. The manager does not store VNC passwords.

![Direct address, Viewer version and transfer confirmation](docs/images/vnc-1.png)

1. **Connect with UltraVNC.** Install UltraVNC Server in the Windows guest, set a password and enable file transfer. Enter the guest’s LAN or Tailscale IPv4 address and listening port. Click **Test**, then **Save and connect**. You can also create a desktop shortcut. Allow only trusted peers and keep VNC off the public internet.
2. **Send and receive files.** After signing in, click the yellow folder in Viewer. Select a local file on the left and click **Send >>** to upload. Select a guest file on the right and click **<< Receive** to download. The connection test checks the VNC greeting only. Mark transfers as verified after testing both directions.
3. **Watch startup with VMware.** Choose **Boot console** at the bottom right for startup or recovery. Configure VMware’s built-in VNC first. It works before the guest service starts and does not support UltraVNC file transfer.

**Live preview.** Switching to a running VM requests one frame. Auto-refresh defaults to 5 seconds. Enter 1–300 seconds and press Enter. Uncheck the option to keep only the refresh on switch. The manager remembers your settings and pauses periodic captures while minimized or on another tab.

**3.3.6 fix · Automatic previews for encrypted VMs** — Save the VM’s encryption password in the **Password** tab first. On selection and periodic refresh, the manager uses Windows DPAPI to read the current user’s saved password for that VM. If no usable password is available, background capture skips the frame without prompting. Unencrypted VMs skip password lookup.

![UltraVNC at top right and Boot console at bottom right](docs/images/console-1.png)

The screenshots use a demo VM and a documentation address. Supply your own values. In a direct Tailscale test, we uploaded a 1 MiB random file to the guest desktop and downloaded it to an empty local folder. Both SHA-256 hashes matched.

### Other ways to move files

- **Files** — On the VMware host, browse both panes, drag one file across and confirm the paths. Requires VMware Tools and guest credentials.
- **Shared folders** — Check paths defined in the VMX. Select a missing local directory and click **Create selected folder**. Path existence does not guarantee guest access.

## 3.3.2 · Automatic VM password migration

Launch the app with the original Windows account and unchanged VMX path. Startup, selecting an encrypted VM and **Rescan VMs** check for a matching legacy record. Windows DPAPI validates the record in memory. Only the encrypted file is copied. Existing records and older files are preserved. Check the **Password** tab for saved status.

- This applies to VM encryption passwords only. Guest Windows and VNC credentials are separate.
- Revalidate manually after an account, path or password change, or if the legacy record is damaged or ambiguous.
- Forgetting a password clears the current record and prevents automatic reimport. Older versions retain their own copy. Keep credential files private.

**Shared Folders** — Press **Alt+7** to add, edit, remove, enable or disable shares and choose read-only or writable access. Guest access requires working VMware Tools.

## 3.3.1 · Automatic discovery and list migration

At startup, the sidebar keeps your current list and adds discovered VMs in the background. Choose **Rescan VMs** after adding or moving a VM.

- **Running VMs** come from `vmrun -T ws list`. Discovery never starts, stops or edits a VM.
- **Powered-off VMs** can be found through the current Windows user's VMware `inventory.vmls`, recent entries in `preferences.ini`, and the `Virtual Machines` and `My Virtual Machines` folders under Documents, including one level of subfolders.
- **Upgrades** merge existing local VMX paths from `%LOCALAPPDATA%\*-VMwareManager\machines.txt`. Legacy lists are left untouched. Changes to an existing catalog create a `machines.txt.bak` backup.

Discovery deduplicates full paths and skips whole-drive and network-share scans. Temporarily unavailable entries stay in the catalog. Removed entries stay hidden until you reimport them with **Ctrl+O**. Use the same shortcut for custom locations. The feature screenshots below show 3.3.

## With Workstation and vmrun already available, is this reinventing the wheel?

On a Windows Server 2016 host, the Workstation 26H2 window failed to open because `SetDialogDpiChangeBehavior` was unavailable. On the same machine, `vmrun` could still list and start VMs. That gap is why I built vmrun Manager.

**VMware still runs the VMs.** vmrun Manager calls the existing `vmrun` and `vmcli` tools and uses Windows `netsh` to manage PortProxy. Its contribution is bringing the steps of a maintenance task into one window so you can inspect the current state before deciding what to change.

### What does 3.3 save an operator from doing manually?

- **Manage VMs when the Workstation window will not open.** As long as the underlying VMware services and relevant commands still work, you can list VMs, start them in the background and shut them down gracefully.
- **Find a command by task.** Press **Ctrl+K** to search forms for 47 commands. Copy the underlying command from the bottom bar as a starting point for troubleshooting or scripting.
- **Trace traffic before opening a port.** Check the live adapter mode and guest IP, then inspect VMware NAT and Windows PortProxy rules in separate tabs on the same Network page.
- **Verify a live adapter change.** On supported systems, the tool backs up the VMX and reads the adapter state again after switching. If the switch fails, it attempts to restore the previous state and reports the result.

For example, TCP port 18080 is listening on the host, but clients cannot connect. Compare the current guest IPv4 address with the destination in the forwarding rule. If DHCP assigned a new address, you can spot the stale destination before adding a duplicate rule.

## New in 3.3: disk management and utilities

### Disks · Ctrl+Alt+D

Select a disk and choose **Analyze space** to compare virtual capacity with VMDK file size. The demo disk below has 64 MiB of capacity but its sparse file takes just 0.06 MiB. **Compact** reclaims eligible space. **Expand** increases capacity and leaves partition resizing to the guest OS.

![Space analysis and disk conversion controls on a 64 MiB test disk](docs/images/disks-1.png)

Check the disk chain, defragment or attempt a repair on a copy. Convert to a single or split disk with sparse or preallocated storage. Conversion writes `converted.vmdk` and leaves the VMX attachment unchanged.

### Utilities · Ctrl+Alt+U

| Goal | Tool |
| --- | --- |
| Inspect a VM | **Health check** reports disks, snapshots, adapters and VMware Tools status. |
| Trace a connection | **Network diagnosis** lists adapters, IP, gateway, VMnet8 forwarding and Windows PortProxy. The separate guest HTTPS test requires a guest login. |
| Reclaim disk space | **Optimize all** defragments and compacts sparse disks on a copy, then checks their chains. Savings depend on disk contents. |
| Back up or move a VM | **Back up** and **Portable archive** create and test a 7z archive. Portable uses higher compression. Handle external ISOs and host networking separately. |

![Health check on a powered-off lab VM with zero snapshots and a disconnected NAT adapter](docs/images/quick-1.png)

> [!IMPORTANT]
> Shut down the VM normally before disk maintenance or archiving. Choose a local destination outside the source folder. The tool copies the entire folder, verifies each file with SHA-256 and keeps both the original and the working copy. Allow space for the copy and output. Check for private files before sharing.
>
> Use a self-contained VM in a single directory without subfolders. Detected snapshots block disk changes. Encrypted or vTPM VMs support folder backup only. The encrypted disk chain cannot be verified. Test restores in isolation even after archive verification.

Disk operations require VMware's `vmware-vdiskmanager.exe`. Archiving also requires `%ProgramFiles%\7-Zip\7z.exe`.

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

## Daily operations

- **Power and hardware** — Start in the background, pause, resume or shut down gracefully. The tool checks that the VM is offline and backs up the VMX before applying CPU, core or RAM changes.
- **Live network switching** — Switch between NAT, bridged and host-only on supported systems. Expect a brief disconnect and keep a separate management path available.
- **Guest operations** — Transfer files, manage shares, list processes and launch programs. Some actions require VMware Tools and guest credentials.
- **VNC and credentials** — Launch UltraVNC Viewer against a loopback listener. Optionally remember the VM encryption password using Windows DPAPI under the current user. Guest credentials are separate.
- **Keyboard and appearance** — Traditional Chinese is the default. English, Simplified Chinese and light and dark themes are available. Press **F1** to search 22 shortcuts or **Alt+1 through Alt+0** to switch between the first ten tabs.

## Build and run

Use 64-bit Windows, Windows PowerShell 5.1 and .NET Framework 4.x with WPF and the C# compiler. Install VMware Workstation and check for `vmrun.exe` and `vmcli.exe` in `%ProgramFiles%\VMware\VMware Workstation`. VNC also requires `%ProgramFiles%\uvnc\UltraVNC\vncviewer.exe`.

```powershell
git clone https://github.com/eric2100/vmrun-manager.git
cd vmrun-manager
.\Build.ps1
.\Vmrun338-beta.1.exe
```

The build runs tests and produces a single executable. If needed, press **Ctrl+O** to import an existing `.vmx`. Check compatibility on a test VM first. Settings live in `%LOCALAPPDATA%\VmrunManager`.

## Scope and issue reports

Run the application on the VMware host. The VMware boot console defaults to loopback. Arrange a secure tunnel separately for remote access. PortProxy supports IPv4 TCP only and changes may require elevation. The optional internet test contacts `https://example.com` from the guest. Form tests cover all 47 commands. Runtime support varies by Workstation version and host and guest configuration.

When [reporting an issue](https://github.com/eric2100/vmrun-manager/issues), include Windows, Workstation and app versions, steps to reproduce, expected behavior and actual results. Remove credentials, hostnames, IP and MAC addresses and private paths from commands, logs and screenshots.

This is an independent community project. VMware Workstation and UltraVNC are distributed separately.
