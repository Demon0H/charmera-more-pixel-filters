# More Pixel Filters

[简体中文](README.zh-CN.md)

Six pixel-art filters for the tested KODAK CHARMERA firmware: three palettes, each with detailed **H (400×300)** and soft **L (200×150)** variants, Bayer 8×8 dithering, and native up/down-button selection.

![Six filters applied to one AI-generated source](assets/demo/comparison.png)

## Windows: one-line launch

Paste this into **PowerShell**:

```powershell
irm https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/install.ps1 | iex
```

Or [download the standalone PowerShell script](dist/2026.11.14.1/more-pixel-filters.ps1). From its download folder, run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\more-pixel-filters.ps1
```

The tool uses built-in Windows PowerShell 5.1 and .NET Framework; no Python, CMD wrapper, or separate application EXE is required. The online launcher also works from PowerShell 7 by launching the built-in Windows PowerShell engine for the tool. SHA256 is checked before opening the menu; flashing does not start automatically. The execution-policy option applies only to that process.

```text
0 Exit
1 Install (automatic backup)
2 Back up current firmware
3 Restore first backup
L Language / 语言
```

The tool detects your **Windows display language**: Chinese displays Simplified Chinese; other languages use English. Detection failures fall back to English. Press **L** to switch at any time in the menu. For an explicit override, use `-Language en`, `-Language zh-CN`, or `-Language auto` with the downloaded script, or set the `MORE_PIXEL_FILTERS_LANG` environment variable before online launch. This setting does not change Windows itself.

Insert the SD card and connect the camera over USB. Start with option 2 to check backup operation. Installation reads the complete 2 MiB Flash twice and verifies both reads before staging an upgrade. Follow the prompts to disconnect USB, check battery charge, power off/on, and wait for **Upgrade 100%** without removing power or the card. Reboot and reconnect USB so the tool can read back the actual firmware and clean up its own upgrade file.

**Windows only. macOS support is deferred until hardware testing is available.**

## Download the modified firmware

- [Modified firmware: JH_5408202611130001_0F14583C.bin](firmware/modified/JH_5408202611130001_0F14583C.bin)
- [SHA256SUMS](firmware/modified/SHA256SUMS)
- SHA256: `23704722a192371387c69ce5317ab6c28177316e129b317d88db7b3438a95053`

This is the same modified firmware as the previous release. The update to tool language selection does **not** change the camera firmware. Only the modified image is distributed; original/stock firmware and personal backups are not published. Downloading the BIN does not check camera compatibility or create a backup. The installer performs those checks; use it for the guided workflow.

## Six examples from the same source

The source is an AI-generated everyday Beijing street scene. All six results use that **same source** and the actual C capture-filter kernels. These are algorithm demonstrations, not photographs captured on the camera; lens, exposure, sensor processing, and JPEG compression are not simulated.

![Unfiltered source](assets/demo/original.png)

| Palette | H: 400×300 logical pixels | L: 200×150 logical pixels |
|---|---|---|
| Teal & orange | ![H1](assets/demo/H1.png) | ![L1](assets/demo/L1.png) |
| Moss & plum | ![H2](assets/demo/H2.png) | ![L2](assets/demo/L2.png) |
| Green screen | ![H3](assets/demo/H3.png) | ![L3](assets/demo/L3.png) |

The camera saves photos at its original 1440×1080 dimensions. [Generated source](assets/demo/source-generated.png) · [Prompt](assets/demo/generation.json) · [Processing parameters and hashes](assets/demo/manifest.json).

## Compatibility and recovery

This tool supports **only the tested firmware hashes and an existing supported USB debug bridge**. It is not a universal installer for all CHARMERA cameras or unknown stock firmware. Unknown firmware is rejected. The camera's own SD updater performs installation; the tool sends no USB Flash erase/write commands.

Backups remain local in `%LOCALAPPDATA%\CharmeraStudio\backups`. The first valid backup is preserved separately in `original-firmware` and is never replaced by subsequent installations. Option 2 saves the firmware currently installed; option 3 restores the first preserved backup. On the test camera, the earliest backup is an intermediate debug-bridge build without the added filters, **not** the pre-modification factory firmware. Recovery still requires a working camera SD updater.

## Validation and source

The RAM version of the filters and flash fix passed the owner's camera tests. The permanent `202611130001` flash-fix image still needs a new cold-boot hardware test. Windows tool validation is offline simulation plus menu/download checks; it is not a complete camera emulator. [Validation](docs/validation.md) · [Language checks](docs/i18n-verification.json).

Tool source: [src/charmera_cmd.cs](src/charmera_cmd.cs). Filter kernel: [src/retro_fast.c](src/retro_fast.c). Camera integration: [src/retro_camera_plugin.c](src/retro_camera_plugin.c). Translation catalogs: [locales](locales). The 83 translated messages are embedded in the tool source so the download remains a single file. [tools/repack.py](tools/repack.py) repacks the tool source; it does not rebuild ARM firmware.

Dithering and color metrics reference [retro-pixelizer](https://github.com/chixi4/retro-pixelizer); camera research references [charmera-sboy](https://github.com/azbezd/charmera-sboy). Third-party notices are retained in [LICENSES](LICENSES). Camera firmware and trademarks belong to their respective owners. This project is not affiliated with Kodak/RETO.

## Star History

[![Star History Chart](https://api.star-history.com/svg?repos=Demon0H/charmera-more-pixel-filters&type=Date)](https://star-history.com/#Demon0H/charmera-more-pixel-filters&Date)
