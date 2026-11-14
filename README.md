# 更多像素滤镜

为本机 KODAK CHARMERA 增加六种像素滤镜，通过原生上下键切换。三种配色，每种都有细腻 H 和柔和 L 两档；保留 Bayer 8×8 抖动和左下角 H/L 标记。

![六种滤镜，同一张原图](assets/demo/comparison.png)

## 一行启动

在 Windows 的 **CMD** 中粘贴这一行，即可联网下载、校验并打开菜单：

```bat
powershell -NoProfile -ExecutionPolicy Bypass -Command "irm https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/install.ps1 | iex"
```

也可以直接下载 [更多像素滤镜.cmd](dist/2026.11.13.1/more-pixel-filters.cmd)，双击运行。无需安装 Python 或单独的刷写 EXE；使用 Windows 自带 PowerShell 5.1 和 .NET Framework。联网入口会校验完整脚本的 SHA256，菜单打开后由你选择操作。

```text
0 退出
1 一键安装（自动备份）
2 备份原固件
3 恢复原固件
```

先插好 SD 卡、连接相机 USB。首次使用可先选择 2，确认双份备份成功，再选择 1。安装及恢复时按提示拔线、关机再开机，等待 Upgrade 到 100%，期间不要断电或拔卡；完成后重新开机接回 USB，工具自动读取实际固件验证并清理自身升级文件。

## 六种效果

以下原图由 AI 生成，六张效果图全部通过**同一张原图**和相机实际使用的 C 拍照滤镜内核产生。它们是算法演示，不是相机实拍；未模拟镜头、曝光和 JPEG 压缩。

![生成的原图](assets/demo/original.png)

| 配色 | H：400×300 逻辑像素 | L：200×150 逻辑像素 |
|---|---|---|
| 青橙海报 | ![H1](assets/demo/H1.png) | ![L1](assets/demo/L1.png) |
| 苔绿暗紫 | ![H2](assets/demo/H2.png) | ![L2](assets/demo/L2.png) |
| 绿屏点阵 | ![H3](assets/demo/H3.png) | ![L3](assets/demo/L3.png) |

H 的颗粒更细，L 的颗粒更大。相机照片保存尺寸仍为 1440×1080。可下载 [生成原图](assets/demo/source-generated.png)，查看 [生成提示词](assets/demo/generation.json) 和 [处理参数/文件哈希](assets/demo/manifest.json)。

## 兼容与备份

目前仅支持已经验证的本机固件哈希，**不能宣称适用于所有 CHARMERA 或未知原厂固件**。需要已有的 USB 调试桥；未知版本会停止操作。工具通过相机的 SD 开机升级器写入，不发送 USB Flash 擦写命令。

每次安装前完整读取 2 MiB Flash 两次并核对一致，备份存放在 `%LOCALAPPDATA%\CharmeraStudio\backups`。首次有效备份另存至 `original-firmware`，后续安装不会覆盖。第 2 项备份的是当前固件；第 3 项恢复首次保留的有效备份。这台测试相机最早的备份是无新增滤镜的过渡版，保留 USB 调试桥，不是刷桥前的出厂固件。已有备份不能保证相机无法启动升级器时仍可恢复。

## 验证状态

六种滤镜及闪光修复的临时版已经过本机实拍反馈确认。当前永久包为 `202611130001`，尚未再次刷入验证冷启动。新的 CMD 工具通过离线模拟、菜单及文件检查，尚未实机运行这版脚本。详见 [验证说明](docs/validation.md)。

## 源码与致谢

USB/备份/菜单源码在 [src/charmera_cmd.cs](src/charmera_cmd.cs)，滤镜内核在 [src/retro_fast.c](src/retro_fast.c)，接入代码在 [src/retro_camera_plugin.c](src/retro_camera_plugin.c)。[tools/repack.py](tools/repack.py) 可用新的工具源码重新打包 CMD；它不会重编译 ARM 固件。

抖动和颜色度量参考 [retro-pixelizer](https://github.com/chixi4/retro-pixelizer)，相机研究参考 [charmera-sboy](https://github.com/azbezd/charmera-sboy)。相关第三方许可保留在 [LICENSES](LICENSES)。原相机固件及品牌属于各自权利人；本项目与 Kodak/RETO 无隶属关系。
