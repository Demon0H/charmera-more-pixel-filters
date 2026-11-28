# 从源码重建固件

依赖：[Zig 0.13.0](https://ziglang.org/download/0.13.0/release-notes.html)、Python 3.10+。
基础固件已在仓库的 `firmware/bridge/` 中，无需私人备份文件。

在仓库根目录执行：

```powershell
python tools/arm/build.py --zig C:/tools/zig-0.13.0/zig.exe
```

将编译器路径换成自己的路径；如果 Zig 已加入 PATH，可省略 `--zig`。
构建顺序为：两次链接载荷 → 生成重定位表和常量 → 编译引导代码 → 打包。
全程离线，产物只写入 `build/arm/`。

产物：

```text
build/arm/JH_5408202611130001_0F14583C.bin
```

已在 Windows、Zig 0.13.0（Clang 18.1.6）下验证与仓库成品**逐字节一致，差异 0**：

```text
SHA256 23704722a192371387c69ce5317ab6c28177316e129b317d88db7b3438a95053
```

`manifest.json` 记录实际比较结果、符号、常量和源码哈希；`commands.json` 记录完整编译参数。
ELF 的调试路径随目录改变；本次差异仅在 `.debug_info`、`.debug_str`、`.debug_line`，最终 bin 不受影响。
其他主机平台尚未实测，构建脚本仍会比较最终 bin，遇到差异即失败。
修改源码后用 `--allow-different --stamp YYYYMMDDhhmm` 构建开发版；不要据此假定它已经通过实机测试。

## 离线测试

```powershell
python -m pip install -r tools/arm/requirements-test.txt
python tools/arm/verify.py
python tools/arm/verify_ram_test.py
```

第一项验证启动、重定位和失败回退；第二项用 ARM 模拟器跑完整 RAM 加载流程及中断清理。
两者都不连接相机。详细布局、全部参数和重建说明见 [构建格式说明](tools/arm/FORMAT.md)。

## RAM 临时加载

仅适用于本项目已验证型号、**调试桥固件的干净冷启动**，插卡后进入 USB 存储模式。
已运行永久版或其他 RAM 插件时会拒绝加载；此工具不负责刷入调试桥。

先做上述构建和离线测试。默认命令只测试内存读取替身：

```powershell
python tools/arm/ram_test.py
```

需要实际加载时，在可访问相机盘符的管理员终端执行，替换 `D:`：

```powershell
python tools/arm/ram_test.py --device --drive D: --confirm-ram-test
```

它通过调试桥临时改写 RAM，运行永久版引导代码和滤镜基准测试，**不写 Flash，也不放置 SD 升级文件**。
完成后还原临时 SPI 读取入口及工作区，保留滤镜和 USB 返回拍照补丁直到关机。
随后可拔 USB，手动检查 H/L 滤镜、暗处闪光拍照和保存，再接回 USB；结果写入 `ram-test-*.json`。
异常时停止测试并关机重开。独立整理后的脚本已通过离线流程验证，本次没有重新做实机测试。
