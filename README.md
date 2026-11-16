# 更多像素滤镜

[English](README.en.md)

为 KODAK CHARMERA 增加六种像素滤镜，使用相机上下键切换。

## 一行启动

在 **PowerShell** 中运行：

```powershell
irm https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/install.ps1 | iex
```

## 下载

[安装工具.ps1](dist/2026.11.15.2/more-pixel-filters.ps1) · [初始调试桥](firmware/bridge/README.md) · [改版固件.bin](firmware/modified/JH_5408202611130001_0F14583C.bin) · [备用恢复固件](firmware/recovery/README.md)

备用恢复固件保留调试桥，没有新增滤镜，**不是纯原厂固件**。

## 使用

```text
0 退出
1 一键安装（刷桥 → 备份 → 滤镜）
2 下载备用恢复固件
3 恢复固件
L 切换语言
```

插好 SD 卡并连接 USB，选择 `1`：

1. 没有调试桥时，输入 `yes`，按提示先刷桥；已有可用调试桥则跳过。
2. 刷桥到 100% 后按工具提示接回 USB。工具读取两次完整固件，校验并保留备份，然后删除桥升级文件。
3. 再输入一次 `yes`，刷入像素滤镜版；接回电脑验证后清理升级文件。

升级期间不要断电或拔卡。手动刷桥步骤见[这里](firmware/bridge/README.md)，两个升级文件不要同时放卡里。

## 滤镜效果

| 配色 | 细腻 · 400×300 逻辑像素 | 柔和 · 200×150 逻辑像素 |
|---|---|---|
| 青橙海报 | **H1**<br>![H1 青橙海报](assets/demo/H1.png) | **L1**<br>![L1 青橙海报](assets/demo/L1.png) |
| 苔绿暗紫 | **H2**<br>![H2 苔绿暗紫](assets/demo/H2.png) | **L2**<br>![L2 苔绿暗紫](assets/demo/L2.png) |
| 绿屏点阵 | **H3**<br>![H3 绿屏点阵](assets/demo/H3.png) | **L3**<br>![L3 绿屏点阵](assets/demo/L3.png) |

六张效果使用[同一张 AI 原图](assets/demo/source-generated.png)，由实际滤镜内核处理，非相机实拍。

## 兼容与恢复

- 仅适用于 Windows、KODAK CHARMERA。流程为刷桥 → 备份 → 刷滤镜；其他硬件批次兼容性未确认。已有调试桥时先备份再更新。
- **首次刷桥前无法备份原厂固件。保存的是刷桥后的固件，不是纯原厂备份。**备份不一致或版本不匹配时，不会继续刷滤镜。
- 备份：`%LOCALAPPDATA%\CharmeraStudio\backups`；首次保留：`original-firmware`；备用下载：`recovery`。`3` 优先恢复已有本机备份，没有时使用公共备用固件。
- 恢复要求 SD 升级入口仍能启动，不能保证救活所有砖机。升级后读取两次完整固件并核对已知目标哈希，验证成功才清理升级文件。

## Star History

[![Star History Chart](https://api.star-history.com/svg?repos=Demon0H/charmera-more-pixel-filters&type=Date)](https://star-history.com/#Demon0H/charmera-more-pixel-filters&Date)
