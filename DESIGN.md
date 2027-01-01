# Desktop console

The operator should be able to identify the VM, confirm its power state and inspect its screen before choosing an action.

## Window

- The left rail holds import, discovery and VM search above the machine list. Keep command search and the keyboard guide together below it. The list uses filenames, with full paths available on hover.
- The main workspace keeps identity, state and power controls above the twelve tabs. Keep tab order fixed across selections. The console shows the machine name and capture time next to the image. The raw command stays visible in the bottom strip.
- Below 960 logical pixels, reduce rail width, control padding and tab spacing. The console should fit at 800 × 540. Dense management pages can scroll.

## Visual language

Use Segoe UI with Microsoft JhengHei UI and Microsoft YaHei UI fallbacks. Use 13–15 px for controls, 16 px for VM names in the rail and 25 px for the active name. Use Consolas for commands and log text.

The rail and preview header share a dark blue ground. Reserve saturated blue for principal actions and active tabs. Selected VM rows use a full outline and lighter background. Mint, amber and muted blue distinguish running, paused or unknown, and stopped states. Always display the translated status text as well.

## Interaction

Search leaves the current selection intact until Enter. An incomplete inventory must clear stale status and disable power operations. Show verified update stages, keep raw logs local and offer a separate copyable summary.
