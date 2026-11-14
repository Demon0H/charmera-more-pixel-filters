# 更多像素滤镜

[English](README.en.md)

为 KODAK CHARMERA 增加六种像素滤镜，使用相机上下键切换。

## 一行启动

在 **PowerShell** 中运行：

```powershell
irm https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/install.ps1 | iex
```

## 下载

[安装工具.ps1](dist/2026.11.14.2/more-pixel-filters.ps1) · [改版固件.bin](firmware/modified/JH_5408202611130001_0F14583C.bin) · [固件校验值](firmware/modified/SHA256SUMS)

只提供改版固件，不发布原版固件和个人备份。

## 使用

```text
0 退出
1 一键安装（自动备份）
2 备份当前固件
3 恢复首次备份
L 切换语言
```

插好 SD 卡并连接 USB，选择 `1`，阅读风险提示并输入 `yes` 继续，按提示完成升级并接回电脑验证。升级期间不要断电或拔卡。

## 滤镜效果

| 配色 | 细腻 · 400×300 逻辑像素 | 柔和 · 200×150 逻辑像素 |
|---|---|---|
| 青橙海报 | **H1**<br>![H1 青橙海报](assets/demo/H1.png) | **L1**<br>![L1 青橙海报](assets/demo/L1.png) |
| 苔绿暗紫 | **H2**<br>![H2 苔绿暗紫](assets/demo/H2.png) | **L2**<br>![L2 苔绿暗紫](assets/demo/L2.png) |
| 绿屏点阵 | **H3**<br>![H3 绿屏点阵](assets/demo/H3.png) | **L3**<br>![L3 绿屏点阵](assets/demo/L3.png) |

六张效果使用[同一张 AI 原图](assets/demo/source-generated.png)，由实际滤镜内核处理，非相机实拍。

## 兼容与备份

- 仅支持 Windows 和已验证、已有调试桥的相机固件，不是通用刷机工具。
- 备份保存在 `%LOCALAPPDATA%\CharmeraStudio`；恢复的是首次有效备份，不保证是出厂固件。
- 闪光修复临时版已实测；当前永久包的冷启动仍待验证。

## Star History

[![Star History Chart](https://api.star-history.com/svg?repos=Demon0H/charmera-more-pixel-filters&type=Date)](https://star-history.com/#Demon0H/charmera-more-pixel-filters&Date)
