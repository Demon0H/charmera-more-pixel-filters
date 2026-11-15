# 更多像素滤镜

[English](README.en.md)

为 KODAK CHARMERA 增加六种像素滤镜，使用相机上下键切换。

## 一行启动

在 **PowerShell** 中运行：

```powershell
irm https://raw.githubusercontent.com/Demon0H/charmera-more-pixel-filters/main/install.ps1 | iex
```

## 下载

[安装工具.ps1](dist/2026.11.15.1/more-pixel-filters.ps1) · [改版固件.bin](firmware/modified/JH_5408202611130001_0F14583C.bin) · [备用恢复固件](firmware/recovery/README.md)

备用恢复固件保留调试桥，没有新增滤镜，**不是纯原厂固件**。

## 使用

```text
0 退出
1 一键安装 / 更新
2 下载备用恢复固件
3 恢复固件
L 切换语言
```

插好 SD 卡并连接 USB，选择 `1`。工具先下载并校验备用恢复固件；输入 `yes` 后准备 SD 升级文件，按提示完成升级并接回电脑验证。**原厂机无需提前刷调试桥，也不进行刷前固件备份。**升级期间不要断电或拔卡。

## 滤镜效果

| 配色 | 细腻 · 400×300 逻辑像素 | 柔和 · 200×150 逻辑像素 |
|---|---|---|
| 青橙海报 | **H1**<br>![H1 青橙海报](assets/demo/H1.png) | **L1**<br>![L1 青橙海报](assets/demo/L1.png) |
| 苔绿暗紫 | **H2**<br>![H2 苔绿暗紫](assets/demo/H2.png) | **L2**<br>![L2 苔绿暗紫](assets/demo/L2.png) |
| 绿屏点阵 | **H3**<br>![H3 绿屏点阵](assets/demo/H3.png) | **L3**<br>![L3 绿屏点阵](assets/demo/L3.png) |

六张效果使用[同一张 AI 原图](assets/demo/source-generated.png)，由实际滤镜内核处理，非相机实拍。

## 兼容与恢复

- 仅适用于 Windows、KODAK CHARMERA。刷前核对 USB 标识和升级包；不读取原机完整固件，不能确认所有硬件批次兼容。原厂直装流程已离线验证，未刷桥真机仍待实测。
- 备用固件保存在 `%LOCALAPPDATA%\CharmeraStudio\recovery`。`3` 优先恢复已有本机备份；没有时使用公共备用固件，不能还原该机未知的出厂固件。
- 恢复要求 SD 升级入口仍能启动，不能保证救活所有砖机。升级后读取两次完整固件并核对已知目标哈希，验证成功才清理升级文件。

## Star History

[![Star History Chart](https://api.star-history.com/svg?repos=Demon0H/charmera-more-pixel-filters&type=Date)](https://star-history.com/#Demon0H/charmera-more-pixel-filters&Date)
