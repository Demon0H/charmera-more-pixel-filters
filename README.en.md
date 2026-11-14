# More Pixel Filters

[简体中文](README.md)

Six pixel filters for KODAK CHARMERA, selected with the camera's up/down buttons.

## Launch

Run in **PowerShell**:

```powershell
irm https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/install.ps1 | iex
```

## Downloads

[PowerShell installer](dist/2026.11.14.1/more-pixel-filters.ps1) · [Modified firmware](firmware/modified/JH_5408202611130001_0F14583C.bin) · [Firmware checksums](firmware/modified/SHA256SUMS)

Only modified firmware is distributed. Stock firmware and personal backups are not published.

## Usage

```text
0 Exit
1 Install (automatic backup)
2 Back up current firmware
3 Restore first backup
L Switch language
```

Insert the SD card, connect USB, and select `1`. Follow the upgrade and reconnect prompts. Do not disconnect power or remove the card during upgrading.

## Filters

![Six filters](assets/demo/comparison.png)

Teal/orange, moss/plum, and green screen. H: 400×300; L: 200×150 logical pixels.

All six examples use [the same AI-generated source](assets/demo/source-generated.png) and the actual filter kernels. They are not camera photographs.

## Compatibility and backups

- Windows only; requires tested firmware with an existing debug bridge. Not a universal camera flasher.
- Local backups: `%LOCALAPPDATA%\CharmeraStudio`. Restore uses the first valid backup, which may not be factory firmware.
- The RAM flash fix passed hardware tests; the permanent package's cold boot remains unverified.

## Star History

[![Star History Chart](https://api.star-history.com/svg?repos=Demon0H/charmera-more-pixel-filters&type=Date)](https://star-history.com/#Demon0H/charmera-more-pixel-filters&Date)
