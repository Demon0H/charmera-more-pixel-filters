# 初始调试桥 / Initial debug bridge

[下载 .bin](JH_5408202611020010_0F065D54.bin) · [SHA256](SHA256SUMS)

以下为旧版工具的调试流程。当前安装器直接走 SD 升级，两版均不提供原版固件或恢复工具。

安装顺序：**刷调试桥 → 核对并保留两份固件备份 → 刷像素滤镜版**。已有可用调试桥时，工具跳过第一步。

工具会提示两次输入 `yes`，分别确认刷桥和刷滤镜。第一次无法备份刷桥前的原厂固件；中间保存的是刷桥后的完整固件。

手动安装：

1. 将此文件保持原名放入 SD 根目录，只保留这一个 `JH_*.bin`。确保电量充足，断开 USB，关机再开机，等待 Upgrade 到 100%。期间不要断电或拔卡。
2. 关机，用读卡器删除桥升级文件，再将卡放回相机，开机接 USB。没有读卡器时：关机取卡 → 不插卡开机等待约 5 秒 → 保持开机插回卡 → 接 USB，中间不要再关机。
3. 运行安装工具并选 `1`，工具读取两份完整固件、校验并保留备份，然后提示刷入滤镜版。两种升级文件不要同时放卡里。

文件名使用单独的时间戳，防止原厂固件跳过首次刷桥；**不要改名，也不要在刷桥成功后留在卡上**。

仅适用于已验证版本的 KODAK CHARMERA，其他硬件批次兼容性未确认。首次刷桥有变砖风险。

Legacy debug workflow. The current installer stages the SD upgrade directly, and provides neither factory firmware nor a restore tool for either batch.

Order: **flash bridge -> verify and preserve two full firmware backups -> flash filters**. The tool skips the first step if the bridge is already available and asks for `yes` before each firmware overwrite. A pre-bridge stock backup is unavailable; the preserved backup is post-bridge firmware.

Manual use: keep this filename and place only this `JH_*.bin` at the SD root. With sufficient battery charge, disconnect USB, power off/on, and wait for 100% without interrupting power or removing the card. Power off and remove the upgrade file using a card reader, then boot and reconnect USB. Without a reader: power off/remove card -> boot without it and wait 5 seconds -> insert the card while powered on -> connect USB without another reboot. Run installer option `1` to back up twice before flashing filters. Never stage both upgrade files together.

The filename uses a separate timestamp to prevent a stock-version skip. Do not rename it or leave it on the card after successful bridge installation. Other hardware revisions remain unverified, and recovery requires a working SD updater.
