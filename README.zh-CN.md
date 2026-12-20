# 更多像素滤镜

[English](README.en.md)

为 KODAK CHARMERA 增加六种像素滤镜，使用相机上下键切换。

## 一行启动

在 **PowerShell** 中运行：

```powershell
irm https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/install.ps1 | iex
```

## 下载

[安装工具.ps1](dist/2026.11.28.3/more-pixel-filters.ps1)

| 支持范围 | 对应原厂固件 / 传感器 | 下载 |
| --- | --- | --- |
| KODAK CHARMERA 1987 早期批次 | v006 / SP140A | [下载固件](firmware/modified/JH_5408202611130001_0F14583C.bin) |
| KODAK CHARMERA 1987 新批次、二代千禧 | v012 / OV9732 | [下载固件](firmware/modified/JH_5408202611280001_0FC56E6B.bin) |

**二代千禧刷入说明**：刷入后，滤镜库会变为一代 CHARMERA 的原生滤镜，加上本项目新增的滤镜。本项目不提供刷回二代千禧原厂固件的方法。

## 安装

1. 在 Windows PowerShell 启动工具。确认是早期 1987（v006 / SP140A）选 `1`，确认是新批次 1987 或二代千禧（v012 / OV9732）选 `2`。款式只是参考，不确定批次就先退出。
2. 输入对应版本和 microSD 盘符，再输入 `yes`。脚本校验固件并写入 SD 卡。两版均可直接走相机 SD 升级流程，无需单独刷调试桥。
3. 安全弹出后关机插卡，再开机等升级到 100%。期间不要断电或拔卡。升级完成后关机，用读卡器删除卡上的升级文件。

如果菜单能打开但进入拍摄界面时卡住，可能是固件与传感器不匹配。再次升级前，先确认硬件批次，并确认 SD 升级入口仍可用。

## 滤镜效果

| 配色 | 细腻 · 400×300 逻辑像素 | 柔和 · 200×150 逻辑像素 |
|---|---|---|
| 青橙海报 | **H1**<br>![H1 青橙海报](assets/demo/H1.png) | **L1**<br>![L1 青橙海报](assets/demo/L1.png) |
| 苔绿暗紫 | **H2**<br>![H2 苔绿暗紫](assets/demo/H2.png) | **L2**<br>![L2 苔绿暗紫](assets/demo/L2.png) |
| 绿屏点阵 | **H3**<br>![H3 绿屏点阵](assets/demo/H3.png) | **L3**<br>![L3 绿屏点阵](assets/demo/L3.png) |

六张效果使用[同一张 AI 原图](assets/demo/source-generated.png)，由实际滤镜内核处理，非相机实拍。

## 兼容与恢复

直接安装只校验写入的 SD 文件，无法自动识别传感器、备份相机固件或刷后回读。

两版如需恢复，请自行下载与相机硬件批次匹配的原版固件，并按其升级说明操作。本项目不提供原版固件、恢复工具或刷回教程。恢复需要相机的 SD 升级入口仍可用。

v012 / OV9732 固件已做过实机测试。

## 许可证

Demon_H 的原创部分采用 [MIT + NO CLAUDE (MITNC-1.0)](LICENSE)。除 Anthropic 等第 2 条列明的主体外，允许商用、修改和分发。再分发时须保留版权声明、许可条款及排除限制。[第三方许可](LICENSES/)保持不变，本许可不授予厂商固件的相关权利。

## Star History

[![Star History Chart](https://api.star-history.com/svg?repos=Demon0H/charmera-more-pixel-filters&type=Date)](https://star-history.com/#Demon0H/charmera-more-pixel-filters&Date)
