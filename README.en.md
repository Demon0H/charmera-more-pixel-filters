# More Pixel Filters

[简体中文](README.md)

Six pixel filters for KODAK CHARMERA, selected with the camera's up/down buttons.

## Launch

Run in **PowerShell**:

```powershell
irm https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/install.ps1 | iex
```

## Downloads

[PowerShell installer](dist/2026.11.14.2/more-pixel-filters.ps1) · [Modified firmware](firmware/modified/JH_5408202611130001_0F14583C.bin) · [Firmware checksums](firmware/modified/SHA256SUMS)

Only modified firmware is distributed. Stock firmware and personal backups are not published.

## Usage

```text
0 Exit
1 Install (automatic backup)
2 Back up current firmware
3 Restore first backup
L Switch language
```

Insert the SD card, connect USB, and select `1`. Read the risk notice and type `yes` to continue, then follow the upgrade and reconnect prompts. Do not disconnect power or remove the card during upgrading.

## Filters

| Palette | Detailed · 400×300 logical pixels | Soft · 200×150 logical pixels |
|---|---|---|
| Teal & orange | **H1**<br>![H1 Teal and orange](assets/demo/H1.png) | **L1**<br>![L1 Teal and orange](assets/demo/L1.png) |
| Moss & plum | **H2**<br>![H2 Moss and plum](assets/demo/H2.png) | **L2**<br>![L2 Moss and plum](assets/demo/L2.png) |
| Green screen | **H3**<br>![H3 Green screen](assets/demo/H3.png) | **L3**<br>![L3 Green screen](assets/demo/L3.png) |

All six examples use [the same AI-generated source](assets/demo/source-generated.png) and the actual filter kernels. They are not camera photographs.

## Compatibility and backups

- Windows only; requires tested firmware with an existing debug bridge. Not a universal camera flasher.
- Local backups: `%LOCALAPPDATA%\CharmeraStudio`. Restore uses the first valid backup, which may not be factory firmware.
- The RAM flash fix passed hardware tests; the permanent package's cold boot remains unverified.

## Star History

[![Star History Chart](https://api.star-history.com/svg?repos=Demon0H/charmera-more-pixel-filters&type=Date)](https://star-history.com/#Demon0H/charmera-more-pixel-filters&Date)
