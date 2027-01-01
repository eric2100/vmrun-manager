# vmrun Manager

## Platform
Windows x64 desktop, C# and WPF on .NET Framework. The portable EXE uses VMware Workstation's command line utilities.

## Users and purpose
Administrators switch between virtual machines while monitoring live workloads, often through a remote desktop. The window should make the selected machine, its verified state, and the effect of each command clear before an action.

## Operating constraints
Keep the VM list, local preferences, and Windows account protected credentials across releases. Previewing a VM must never change its power state. Keep the boot console distinct from guest file transfer. The command bar shows the corresponding command with sensitive arguments withheld.

## Interaction and accessibility
Traditional Chinese is the default. Support English and Simplified Chinese, light and dark appearance, native keyboard focus, the shortcut guide, command search, and a usable layout at 800 × 540. Always pair status color with text. Use local fixtures for screenshots.

## Release channels
Stable builds are the default update channel. Beta builds require opt-in. A stable build supersedes Betas with the same version. Updating restarts only the manager.
