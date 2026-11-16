# 备用恢复固件 / Recovery firmware

[下载 .bin](JH_5408202505201029_0F065D54.bin) · [SHA256](SHA256SUMS)

来自已验证的两份一致实机读回，保留 USB 调试桥，没有新增像素滤镜。**不是纯原厂固件，也不是其他相机的原机备份。**

工具安装前自动下载；菜单 `2` 可单独下载，`3` 可恢复（优先使用已有本机备份）。需手动恢复时，把 `.bin` 保持原名放到 SD 根目录，确保没有其他 `JH_*.bin`，电量充足后关机再开机，等待升级到 100%，不要中断供电或拔卡。

首次给原厂机安装调试桥请使用[初始桥文件](../bridge/README.md)，不要直接使用此恢复包原名；原厂可能将它判定为同版本而跳过。

仅适用于对应版本的 KODAK CHARMERA。需要 SD 升级入口仍能启动，不能保证救活所有砖机或兼容其他硬件批次。恢复成功后清理 SD 上的升级文件。

Two matching hardware readbacks, with the USB debug bridge and no added pixel filters. **Not unmodified stock firmware or a backup of another camera.** The installer downloads it before staging; option `2` downloads it separately, and `3` restores an existing local backup or this shared image. Manual use: keep the filename, place it at the SD root with no other `JH_*.bin`, ensure sufficient battery charge, power off/on, and wait for 100% without interrupting power or removing the card. Remove the upgrade file after success. Requires a working SD updater; recovery of every brick or hardware revision is not guaranteed.

For the first bridge installation on stock firmware, use the [initial bridge filename](../bridge/README.md). The recovery filename may be skipped as the same firmware version.
