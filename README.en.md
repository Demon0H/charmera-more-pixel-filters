# More Pixel Filters

[简体中文](README.md)

Six pixel filters for KODAK CHARMERA, selected with the camera's up/down buttons.

## Launch

Run in **PowerShell**:

```powershell
irm https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/install.ps1 | iex
```

## Downloads

[PowerShell installer](dist/2026.11.28.1/more-pixel-filters.ps1)

[Version 1 firmware](firmware/modified/JH_5408202611130001_0F14583C.bin) · [Version 2 firmware](firmware/modified/JH_5408202611280001_0FC56E6B.bin)

## Install

1. Launch the tool in Windows PowerShell. Choose `1` for a confirmed early 1987 (v006 / SP140A), or `2` for a confirmed later 1987 or Millennium II (v012 / OV9732). The shell design is only a clue. Exit if unsure.
2. Enter the matching version and microSD drive letter, then type `yes`. The tool verifies and stages the image. Both versions use the camera’s SD updater directly, with no separate debug bridge installation.
3. Safely eject, insert the card with the camera off, and power on. Keep power connected and the card inserted until the update reaches 100%. Power off and remove the update file using a card reader.

If Version 1 shows the menu but hangs when entering shooting mode, check the sensor. Consider Version 2 only if OV9732 is confirmed and the SD updater still works.

## Filters

| Palette | Detailed · 400×300 logical pixels | Soft · 200×150 logical pixels |
|---|---|---|
| Teal & orange | **H1**<br>![H1 Teal and orange](assets/demo/H1.png) | **L1**<br>![L1 Teal and orange](assets/demo/L1.png) |
| Moss & plum | **H2**<br>![H2 Moss and plum](assets/demo/H2.png) | **L2**<br>![L2 Moss and plum](assets/demo/L2.png) |
| Green screen | **H3**<br>![H3 Green screen](assets/demo/H3.png) | **L3**<br>![L3 Green screen](assets/demo/L3.png) |

All six examples use [the same AI-generated source](assets/demo/source-generated.png) and the actual filter kernels. They are not camera photographs.

## Compatibility and recovery

Direct installation verifies the staged SD file. It cannot identify the sensor, back up the camera, or verify its firmware after the update.

To restore either version, download the original factory firmware that matches your camera’s hardware batch and follow its update instructions. This project provides neither original factory firmware nor a restore tool. The camera’s SD updater must still work.

Later-batch compatibility was reported by the contributor. This project has not retested it on hardware.

## Star History

[![Star History Chart](https://api.star-history.com/svg?repos=Demon0H/charmera-more-pixel-filters&type=Date)](https://star-history.com/#Demon0H/charmera-more-pixel-filters&Date)
