# More Pixel Filters

[简体中文](README.md)

Six pixel filters for KODAK CHARMERA, selected with the camera's up/down buttons.

## Launch

Run in **PowerShell**:

```powershell
irm https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/install.ps1 | iex
```

## Downloads

[PowerShell installer](dist/2026.11.15.1/more-pixel-filters.ps1) · [Modified firmware](firmware/modified/JH_5408202611130001_0F14583C.bin) · [Recovery firmware](firmware/recovery/README.md)

The shared recovery firmware retains the debug bridge and has no added filters. **It is not unmodified stock firmware.**

## Usage

```text
0 Exit
1 Install / update
2 Download recovery firmware
3 Restore firmware
L Switch language
```

Insert the SD card, connect USB, and select `1`. The tool downloads and verifies recovery firmware first. Type `yes` to stage the SD upgrade, then follow the upgrade and reconnect prompts. **Stock cameras do not need a preinstalled debug bridge; no pre-flash firmware backup is made.** Do not interrupt power or remove the card during upgrading.

## Filters

| Palette | Detailed · 400×300 logical pixels | Soft · 200×150 logical pixels |
|---|---|---|
| Teal & orange | **H1**<br>![H1 Teal and orange](assets/demo/H1.png) | **L1**<br>![L1 Teal and orange](assets/demo/L1.png) |
| Moss & plum | **H2**<br>![H2 Moss and plum](assets/demo/H2.png) | **L2**<br>![L2 Moss and plum](assets/demo/L2.png) |
| Green screen | **H3**<br>![H3 Green screen](assets/demo/H3.png) | **L3**<br>![L3 Green screen](assets/demo/L3.png) |

All six examples use [the same AI-generated source](assets/demo/source-generated.png) and the actual filter kernels. They are not camera photographs.

## Compatibility and recovery

- Windows and KODAK CHARMERA only. Pre-flash checks cover the USB identity and upgrade package, not a full source firmware read or every hardware revision. The direct stock installation flow passed offline tests; hardware testing on an untouched stock camera is pending.
- Recovery downloads: `%LOCALAPPDATA%\CharmeraStudio\recovery`. Option `3` prefers an existing local backup; otherwise it uses the shared recovery image, which cannot reproduce a camera's unknown original firmware.
- Recovery requires a working SD updater; it cannot guarantee recovery from every brick. After upgrading, two full firmware reads must match each other and a known target hash before the tool removes its upgrade file.

## Star History

[![Star History Chart](https://api.star-history.com/svg?repos=Demon0H/charmera-more-pixel-filters&type=Date)](https://star-history.com/#Demon0H/charmera-more-pixel-filters&Date)
