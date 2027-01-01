[繁體中文](README.md) · [English](README.en.md) · [简体中文](README.zh-CN.md)

# vmrun Manager · Langhan Edition

**A Windows desktop tool for managing VMware Workstation VMs, diagnosing connectivity and configuring port forwarding.**

**Stable · [Download 3.3.9 portable · Windows x64 · Vmrun339.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.9/Vmrun339.exe)**

[Vmrun339.exe.sha256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.9/Vmrun339.exe.sha256) · [GitHub Releases · v3.3.9](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.9)

**SHA-256** `ac52460f9e4c6338b1253b71fdcf74da5e9c23c588aa63d4c2954bd5d7c518cf`

## 3.3.10 Beta 2 · Pre-release

**[Download portable EXE · Windows x64 · Vmrun3310-beta.2.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.10-beta.2/Vmrun3310-beta.2.exe)** · [SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.10-beta.2/Vmrun3310-beta.2.exe.sha256) · [GitHub Pre-release](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.10-beta.2)

**SHA-256** `4a389315eb7d923bd3f5c1ec04195a33ab9453567570ad4743a7b040899ebd5c`

Find out what launched `vmware.exe` even after you close the manager. Download one EXE. No Python installation or separate notification server is required.

1. Open **Monitor** at the bottom of the window. For local logs only, leave both fields blank and select **Enable monitor**.
2. For private Telegram alerts, send `/start` to your bot, enter its **Bot Token** and your numeric **Chat ID**, then select **Send test**. Once the message arrives, select **Save settings**. On first use, select **Enable monitor**, then check that both monitoring and **Telegram alerts** are on.
3. **Start monitor automatically** uses Windows Task Scheduler. Enabling the monitor as an administrator adds a boot trigger. Standard users start monitoring at sign-in. **Open manager at sign-in** controls the main window separately and defaults to off.

![Initial monitor and Telegram setup](docs/images/monitor-setup-en.png)

**Alerts and history** · Only VMware GUI launches are selected by default. You can also opt into VM process starts, exits, preview failures and recovery. A `vmware-vmx.exe` exit does not establish whether the guest shut down cleanly. Preview alerts require active auto-refresh in the manager. With Telegram off, the monitor still lists the last 100 GUI launches. A parent that has exited may appear as `unknown`.

**Privacy and verification** · Enabling monitoring creates a helper in `%LOCALAPPDATA%\VmrunManager\Monitor`. Windows DPAPI encrypts the bot token and chat ID for the current account. Alerts may include host, VM and process names and PIDs. The screenshots show the actual UI with sample events and blank identifiers. This build is unsigned. Verify its SHA-256 before running it.

![Selecting alerts and reviewing a sample launch in dark mode](docs/images/monitor-alerts-en.png)

## 3.3.9 · Stable release highlights

- **Background start** — If Windows lacks `SetDialogDpiChangeBehavior`, the manager only offers background start (`nogui`). Desktop shortcuts and VMX file associations can still launch the VMware GUI.
- **Automatic previews** — A timeout stops the affected capture helper. The preview shows issues such as timeouts or missing saved passwords. With auto-refresh enabled, it retries at your configured interval.
- **Launch diagnostics** — While open, the manager can record when `vmware.exe` starts and its parent process name and PID. It omits command lines and passwords. A parent that has already exited may appear as `unknown`.

`%LOCALAPPDATA%\VmrunManager\gui-source.log`

```powershell
Get-FileHash .\Vmrun339.exe -Algorithm SHA256
```

## 3.3.9 · Verify the stable download

> [!WARNING]
> **Windows SmartScreen may show a warning.** `Vmrun339.exe` is unsigned, so Windows may flag it as an unrecognized app.
>
> For a manual download, open PowerShell in the download folder and run `Get-FileHash .\Vmrun339.exe -Algorithm SHA256`. Compare the result with the first field in `Vmrun339.exe.sha256` above. If the values differ, do not run the file.

Install VMware Workstation first, then run the downloaded EXE directly. No setup or extraction required.

## Upgrade to 3.3.9 stable

**From 3.3.8 or 3.3.9 Beta 1**, save your work and close other manager windows. Select **Check for updates** at the bottom right, confirm that the dialog shows **3.3.9** without a Beta label, then select **Update now**. The stable release takes priority over a Beta with the same version number. You can leave Beta updates off.

The manager downloads and verifies the new version, runs a self-test and restarts only the manager. Your VMs keep running. In-app updates keep the original filename, so check the window title for the installed version. For 3.3.6 or earlier, download `Vmrun339.exe` at the top of this page.

Use the same Windows account and VMX paths, and keep the EXE in a writable folder. The upgrade preserves your VM list, DPAPI-protected passwords, preview interval, VNC settings, appearance and update preferences. An in-app update saves the previous executable as `.previous`.

By default, the manager checks for stable releases at startup and every 24 hours. If you previously enabled **Include Beta updates**, you will continue to receive notifications about future Betas. Clear this option under **Check for updates** to receive stable releases only. This will not downgrade the installed version.

[3.3.8](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.8) · [3.3.9 Beta 1](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.9-beta.1)

## What's new in 3.3.8

- **Redesigned workspace** with a navy sidebar for VMs, power states and common tools. Switch the workspace on the right between light and dark themes.
- **Find a VM** with **Ctrl+F**. Type part of the VMX filename. The full list and your current selection stay in place as you type. Press **Enter** to select the next match or **Esc** to clear the search and return to the list.
- **Update checks** share an in-progress background request when you open the dialog on the same update channel. Select **Check for updates** in the dialog to request a fresh check. A check or download can retry once after a temporary network error.
- **Before installation**, the updater waits up to 20 seconds for an active preview, status check or VM discovery to finish. The new version has up to 60 seconds to complete its self-test. If an update fails, note the stage, error code and log ID shown in the dialog.
- **Update now** installs the version shown in the dialog. Hover over the version message to see its SHA-256 digest. A background check cannot change your selection.
- **Recovery** starts if the new manager exits before it is ready or takes more than 30 seconds to start. The updater tries to close the manager it launched and verifies the original SHA-256 before restoring it. If a file is locked or verification fails, compare the EXE and `.previous` with the digest in the warning. Only use a matching file. Leave your VMs running.
- **VM status checks** block changes that require a full shutdown if the running VM list is incomplete or lock or suspend files remain. If the running VM query times out, discovery can still use local records.
- **Networking and files** now recheck the selected VMware NAT network and rule before editing or deleting a forwarding rule. The Files tab loads the local folder in the background when opened and preserves leading and trailing spaces in guest filenames. Scroll the workspace in smaller windows.
- **Disk jobs** show progress and estimated time remaining during copying and verification. Select **Cancel disk job** to stop. Incomplete `.partial` folders may still take up space. Do not use their contents. For encrypted or vTPM VMs, the log explains that only the archive can be verified.

### View update logs

Select **Check for updates** → **Update log** at the bottom right to see the eight most recent logs. When an update is available, the button at the bottom right shows **Update now** and the version number.

The manager keeps the 32 most recent logs in `%LOCALAPPDATA%\VmrunManager\UpdateLogs`, each limited to 64 KiB. Logs include timestamps, versions, update stages, elapsed time, retries and error codes. The manager never uploads logs automatically. It excludes passwords, private file paths and full download URLs. Review the relevant lines before sharing them in a report.

**From Beta 5**, the in-app update logs the version check, download, verification, self-test, file replacement and startup. **From 3.3.7**, logging starts when 3.3.8 begins its self-test. If 3.3.7 fails during the check or download, you may have no log for that attempt.

## Previous releases and downloads

### 3.3.7 · Previous stable release

[Vmrun337.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.7/Vmrun337.exe) · [Vmrun337.exe.sha256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.7/Vmrun337.exe.sha256) · [GitHub Releases · v3.3.7](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.7)

SHA-256 · `Vmrun337.exe` · `56c11af7ca90453fc056df7e9e30ababc94a225a51bc4f9a9d366a0737154787`

Version 3.3.7 introduced automatic checks and one-click updates for stable releases only.

**Earlier releases** · [3.3.6 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.6/Vmrun336.exe?build=6072bc9) · [3.3.3 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.3/Vmrun333.exe) · [3.3.2 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.2/Vmrun332.exe) · [3.3.1 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.1/Vmrun331.exe) · [3.3 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.0/Vmrun33.exe) · [Previous release 3.2 · EXE](https://github.com/eric2100/vmrun-manager/releases/download/v3.2.0/Vmrun32.exe)

### 3.3.8 Beta history

**Beta 5** · A verification build for checking the complete update log when upgrading from Beta 4.

[Vmrun338-beta.5.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.5/Vmrun338-beta.5.exe) · [SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.5/Vmrun338-beta.5.exe.sha256) · [GitHub Pre-release](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.8-beta.5)

**Beta 4** · Introduced local update logs and retries for temporary network errors. Updates from earlier versions began logging at the Beta 4 self-test.

[Vmrun338-beta.4.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.4/Vmrun338-beta.4.exe) · [SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.4/Vmrun338-beta.4.exe.sha256) · [GitHub Pre-release](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.8-beta.4)

**Beta 3** · Improved update recovery, VM status checks, networking, file handling and disk backups.

[Vmrun338-beta.3.exe](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.3/Vmrun338-beta.3.exe) · [SHA-256](https://github.com/eric2100/vmrun-manager/releases/download/v3.3.8-beta.3/Vmrun338-beta.3.exe.sha256) · [GitHub Pre-release](https://github.com/eric2100/vmrun-manager/releases/tag/v3.3.8-beta.3)

The screenshots below use sample data with no connection to a live VM.

## 3.3.6 · Desktop access and the boot console

Select a VM and open **VNC connections**. Each VM keeps its own address, port and preferred connection. The manager does not store VNC passwords.

![Direct address, Viewer version and transfer confirmation](docs/images/vnc-1.png)

1. **Connect with UltraVNC.** Install UltraVNC Server in the Windows guest, set a password and enable file transfer. Enter the guest’s LAN or Tailscale IPv4 address and listening port. Click **Test**, then **Save and connect**. You can also create a desktop shortcut. Allow only trusted peers and keep VNC off the public internet.
2. **Send and receive files.** After signing in, click the yellow folder in Viewer. Select a local file on the left and click **Send >>** to upload. Select a guest file on the right and click **<< Receive** to download. The connection test checks the VNC greeting only. Mark transfers as verified after testing both directions.
3. **Watch startup with VMware.** Choose **Boot console** at the bottom right for startup or recovery. Configure VMware’s built-in VNC first. It works before the guest service starts and does not support UltraVNC file transfer.

**UltraVNC service repair** runs inside the Windows guest. Run the manager as administrator and choose **Inspect this computer**. Confirming **Back up and repair** saves a configuration backup, restarts UltraVNC and adds a firewall rule for the specified private or Tailscale IPv4 address if needed. This disconnects active sessions. The tool warns about rules that may allow additional peers and leaves existing rules in place. Review which peers can actually connect.

**Live preview.** Switching to a running VM requests one frame. Auto-refresh defaults to 5 seconds. Enter 1–300 seconds and press Enter. Uncheck the option to keep only the refresh on switch. The manager remembers your settings and pauses periodic captures while minimized or on another tab.

**3.3.6 fix · Automatic previews for encrypted VMs** — Save the VM’s encryption password in the **Password** tab first. On selection and periodic refresh, the manager uses Windows DPAPI to read the current user’s saved password for that VM. If no usable password is available, background capture skips the frame without prompting. Unencrypted VMs skip password lookup.

![Windows Lab console with the preview area, UltraVNC connection and Boot console controls](docs/images/console-1.png)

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

Discovery deduplicates full paths and skips whole-drive and network-share scans. Temporarily unavailable entries stay in the catalog. Removed entries stay hidden until you reimport them with **Ctrl+O**. Use the same shortcut for custom locations.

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

![Disk selector with controls for space analysis, expansion and conversion](docs/images/disks-1.png)

Check the disk chain, defragment or attempt a repair on a copy. Convert to a single or split disk with sparse or preallocated storage. Conversion writes `converted.vmdk` and leaves the VMX attachment unchanged.

### Utilities · Ctrl+Alt+U

| Goal | Tool |
| --- | --- |
| Inspect a VM | **Health check** reports disks, snapshots, adapters and VMware Tools status. |
| Trace a connection | **Network diagnosis** lists adapters, IP, gateway, VMnet8 forwarding and Windows PortProxy. The separate guest HTTPS test requires a guest login. |
| Reclaim disk space | **Optimize all** defragments and compacts sparse disks on a copy, then checks their chains. Savings depend on disk contents. |
| Back up or move a VM | **Back up** and **Portable archive** create and test a 7z archive. Portable uses higher compression. Handle external ISOs and host networking separately. |

![Utilities for health checks, network diagnosis, disk optimization, backups and portable archives](docs/images/quick-1.png)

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

Choose one forwarding method per listener. A listening socket alone cannot confirm end-to-end access. Check the guest service and firewalls, then test from a client. Configuring NAT or PortProxy forwarding leaves firewall rules unchanged.

![Separate controls for the adapter, VMware NAT and Windows PortProxy](docs/images/network-1.png)

## Daily operations

- **Power and hardware** — Start in the background, pause, resume or shut down gracefully. The tool checks that the VM is offline and backs up the VMX before applying CPU, core or RAM changes.
- **Live network switching** — Switch between NAT, bridged and host-only on supported systems. Expect a brief disconnect and keep a separate management path available.
- **Guest operations** — Transfer files, manage shares, list processes and launch programs. Some actions require VMware Tools and guest credentials.
- **VNC and credentials** — Launch UltraVNC Viewer against a loopback listener. Optionally remember the VM encryption password using Windows DPAPI under the current user. Guest credentials are separate.
- **Keyboard and appearance** — Traditional Chinese is the default. English, Simplified Chinese and light and dark themes are available. Press **F1** to search 23 shortcuts or **Alt+1 through Alt+0** to switch between the first ten tabs.

## Build and run

Use 64-bit Windows, Windows PowerShell 5.1 and .NET Framework 4.x with WPF and the C# compiler. Install VMware Workstation and check for `vmrun.exe` and `vmcli.exe` in `%ProgramFiles%\VMware\VMware Workstation`. VNC also requires `%ProgramFiles%\uvnc\UltraVNC\vncviewer.exe`.

```powershell
git clone https://github.com/eric2100/vmrun-manager.git
cd vmrun-manager
.\Build.ps1 -Stable
.\Vmrun339.exe
```

The default build uses isolated test data and runs disk safety checks. To exercise VMware disk tools and 7-Zip on temporary disks, set `$env:VMRUN_DISK_TESTS='1'` in the same PowerShell window before building. These tests cannot verify the behavior of your VMs, network or firewall.

If a VM is missing when you start the manager, press **Ctrl+O** to import its `.vmx`. Check compatibility on a test VM first. Settings remain in `%LOCALAPPDATA%\VmrunManager`.

## Scope and issue reports

Run the application on the VMware host. The VMware boot console defaults to loopback. Arrange a secure tunnel separately for remote access. PortProxy supports IPv4 TCP only and changes may require elevation. The optional internet test contacts `https://example.com` from the guest. Form tests cover all 47 commands. Runtime support varies by Workstation version and host and guest configuration.

When [reporting an issue](https://github.com/eric2100/vmrun-manager/issues), include Windows, Workstation and app versions, steps to reproduce, expected behavior and actual results. Remove credentials, hostnames, IP and MAC addresses and private paths from commands, logs and screenshots.

This is an independent community project. VMware Workstation and UltraVNC are distributed separately.
