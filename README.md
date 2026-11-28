# 更多像素滤镜

[English](README.en.md)

为 KODAK CHARMERA 增加六种像素滤镜，使用相机上下键切换。

## 一行启动

在 **PowerShell** 中运行：

```powershell
irm https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/install.ps1 | iex
```

## 下载

[安装工具.ps1](dist/2026.11.28.1/more-pixel-filters.ps1)

[第1版固件](firmware/modified/JH_5408202611130001_0F14583C.bin) · [第2版固件](firmware/modified/JH_5408202611280001_0FC56E6B.bin)

## 安装

1. 在 Windows PowerShell 启动工具。确认是早期 1987（v006 / SP140A）选 `1`，确认是新批次 1987 或二代千禧（v012 / OV9732）选 `2`。款式只是参考，不确定批次就先退出。
2. 输入对应版本和 microSD 盘符，再输入 `yes`。脚本校验固件并写入 SD 卡。两版均可直接走相机 SD 升级流程，无需单独刷调试桥。
3. 安全弹出后关机插卡，再开机等升级到 100%。期间不要断电或拔卡。升级完成后关机，用读卡器删除卡上的升级文件。

如果已经刷了第一版，菜单正常但进拍摄界面卡住，可能是传感器版本不匹配。确认是 OV9732、且 SD 升级入口仍可用，再考虑第二版。**第二版暂不支持还原原厂固件。**

## 滤镜效果

| 配色 | 细腻 · 400×300 逻辑像素 | 柔和 · 200×150 逻辑像素 |
|---|---|---|
| 青橙海报 | **H1**<br>![H1 青橙海报](assets/demo/H1.png) | **L1**<br>![L1 青橙海报](assets/demo/L1.png) |
| 苔绿暗紫 | **H2**<br>![H2 苔绿暗紫](assets/demo/H2.png) | **L2**<br>![L2 苔绿暗紫](assets/demo/L2.png) |
| 绿屏点阵 | **H3**<br>![H3 绿屏点阵](assets/demo/H3.png) | **L3**<br>![L3 绿屏点阵](assets/demo/L3.png) |

六张效果使用[同一张 AI 原图](assets/demo/source-generated.png)，由实际滤镜内核处理，非相机实拍。

## 兼容与恢复

- 直接安装只校验写入的 SD 文件，无法自动识别传感器、备份相机固件或刷后回读。
- 早期批次可使用[备用恢复固件](firmware/recovery/README.md)，其保留调试桥且不含新增滤镜。恢复需要 SD 升级入口仍可用。
- 新批次兼容范围由提交者提供，本项目尚未复测实机。暂未提供对应原厂恢复包，请勿使用早期批次的恢复包。

## Star History

[![Star History Chart](https://api.star-history.com/svg?repos=Demon0H/charmera-more-pixel-filters&type=Date)](https://star-history.com/#Demon0H/charmera-more-pixel-filters&Date)
