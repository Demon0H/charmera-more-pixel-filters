# 构建格式与来源

## 来源

- `payload.ld`、`loader.ld`、编译参数、双链接重定位算法、打包地址和时间戳，取自保留的原始 `build_permanent.py` 及其 ELF、manifest、成品 bin。
- `ram_plugin.ld` 和 `PLUGIN_STATE = arena + 0x80` 取自原始 `ram_retro_plugin.py`。
- 这里的 Python 命令行封装是重新整理的；没有修改 `src/`、既有固件或安装程序。
- `bridge.py`、`ram_test.py` 根据保留的 `camera_memory_reader.py`、`probe_ram_instruction.py`、`allocate_ram_arena.py`、`test_permanent_ram.py` **重建为独立工具**，移除了私人路径和上次会话的 `attached.json` 依赖。新增干净启动检查、独立分配和异常清理；覆盖 RGB 预览/OSD 两个入口。
- `verify.py` 从原启动验证整理而来；`verify_ram_test.py` 是新增的完整 RAM 流程模拟。它们不等于完整相机仿真或新的实机认证。
- 发布 manifest 中 `ram_flash_test_user_confirmed` 对应的是：RAM 加载成功后由使用者拔 USB，测试预览、闪光和保存，再接回。程序不自动触发快门或刷写。

## 基础镜像

读取仓库已有 `firmware/bridge/JH_5408202611020010_0F065D54.bin`，不是网上另找的原厂镜像。
该文件是本机调试桥后的恢复镜像。末尾补 `0x20000` 个 `FF`，得到原构建所用 2 MiB 基础镜像：

| 文件 | SHA256 |
| --- | --- |
| 调试桥 SD bin，0x1e0000 字节 | `af8d0870607bc681ac1f5e858bb827a96255db41bbe9afb3578af33cf6e5cc0d` |
| 补 FF 后，0x200000 字节 | `af780ac2dc4ca3a146d6bbdb5670c5f2584f41aa20535d16ad1762cdde1703e9` |
| 修改后完整镜像，0x200000 字节 | `5c30cc86dd7653cb4c59438e3660b81b97c5c7d45fdc46e3e943c1bb52293523` |

基础镜像必须哈希一致，脚本只依赖仓库内的调试桥镜像。

## 链接布局

所有代码为 ARM little endian、ARM7TDMI、ARM 模式。运行地址和 SPI 文件偏移不要混淆。

| 镜像 | 地址与顺序 |
| --- | --- |
| 永久载荷 | 链接于 `0x10000`。依次 KEEP `.text.permanent_entry`、`.text.plugin_release`、`.text.plugin_benchmark`，然后 `.text*`、`.rodata*`、`.data*`、`.bss*`。 |
| plugin_init | `.text.plugininit` 由 `.text*` 收入；不能随意提前，否则改变二进制和重定位位置。 |
| 插件状态 | `.data.state` 由 `.data*` 收入；当前符号 `state_storage=0x12404`，载荷内偏移 `0x2404`，136 字节。永久版不定义 `PLUGIN_STATE`。 |
| 引导代码 | 链接于 `0x2a2e0`。依次 KEEP `.text.boot_hook`、`.text.boot_load`，然后同样的 text/rodata/data/bss 顺序；`.data.boot` 的 installed 标志在 `0x2a414`。上限 `0x2a5b8`。 |
| RAM 独立插件 | `PLUGIN_LINK=arena+0x800`，`PLUGIN_STATE=arena+0x80`。保留顺序见 `ram_plugin.ld`；不定义 `PERMANENT_PAYLOAD`。 |

这些输入段合在一个有内容的 PROGBITS 输出段 `.text` 中，不把 BSS 改为 NOLOAD。
丢弃 `.ARM.exidx*`、`.ARM.extab*`、`.comment*`。引导代码当前 312 字节，载荷代码/数据及对齐共 9356 字节。

## 编译命令

固定 Zig **0.13.0**，其 `zig cc --version` 为 Clang **18.1.6**。
原 Windows zig.exe SHA256 为 `2e44af5bbf7a72ef8cbdae370284687c95d65a19affa469d2ad0364d905b8e84`。
不支持用任意 GCC/Clang 版本承诺相同输出。

下面命令在仓库根目录运行；参数中的文件按写出的顺序传入。
公共参数（每个编译命令都完整使用这一组）：

```text
cc -target arm-freestanding-eabi -mcpu=arm7tdmi -marm
-Oz -g -fno-lto -std=c11 -Wall -Wextra -Werror
-ffreestanding -ffunction-sections -fdata-sections -fno-builtin
-fno-stack-protector -fno-unwind-tables -fno-asynchronous-unwind-tables
-nostdlib -Wl,--build-id=none -Wl,--gc-sections
```

载荷：`zig <公共参数> -T build/arm/payload.ld -DPERMANENT_PAYLOAD=1 -Wl,--entry=permanent_entry src/retro_fast.c src/retro_camera_plugin.c -o build/arm/payload.elf`。

第二次链接使用相同参数和源码，只将起始地址改为 `0x110000`；生成 `payload-relocation-check.elf`。
`build.py` 自动生成两个脚本并执行两次链接。

然后：

```powershell
python tools/arm/generate_payload.py build/arm/payload.elf build/arm/payload-relocation-check.elf --out build/arm
```

该步骤生成 `payload.bin`、`relocations.json`、`constants.json` 和供查看的 `constants.h`。
引导代码使用相同公共参数，附加完整参数如下：

```text
-T build/arm/loader.ld -Wl,--entry=boot_hook
-DPAYLOAD_BYTES=9728 -DPAYLOAD_FLASH=1097728 -DPAYLOAD_SUM=955062
-DRELOC_COUNT=31 -DRELOC_OFFSET=9356 -DPAYLOAD_LINK=65536 -DENTRY_OFFSET=0
src/retro_boot_loader.c -o build/arm/loader.elf
```

以上常量由实际载荷计算，不是用成品 bin 抽取或写死。
`build.py` 将每次完整 argv 写进 `commands.json`，开发版也不需要手填上述数字。

独立 RAM 插件的常量生成/编译示例：

```powershell
python tools/arm/build_ram.py --arena 0x300000 --zig C:/tools/zig-0.13.0/zig.exe
```

示例得到 `PLUGIN_STATE=0x300080`、`PLUGIN_LINK=0x300800`。
这个地址只演示编译；实际使用必须来自相机分配器拥有的 16 KiB 内存，不能把示例地址直接写进设备。
`build_ram.py` 不安装钩子；完整临时测试使用 `ram_test.py`，它直接测试永久载荷与重定位流程。

## 重定位与打包

1. Zig 0.13 的此链路不能保留所需的最终重定位记录，因此比较两次最终链接的内容。
2. 只接受同长度、4 字节对齐的字发生 `+0x100000` 变化，且原值指向原载荷内部；其他变化立即拒绝。当前得到 31 项 ABS32 偏移。
3. 代码/数据补齐到 4 字节，在 `RELOC_OFFSET` 后附 uint32 little endian 偏移表，再整体补零到 256 字节。目前 `PAYLOAD_BYTES=9728`；`PAYLOAD_SUM` 是全部载荷字节之和模 2^32。
4. `ENTRY_OFFSET=permanent_entry-PAYLOAD_LINK`。启动时按实际分配地址修正表中指针；状态存储也随载荷一起迁移。双链接检查只覆盖当前这一类载荷，新增外部绝对地址、指针编码或新型重定位时需要重新审查算法。
5. 检查基础镜像的载荷保留区全零，将载荷写到 **SPI 文件偏移** `0x10c000`。不是运行地址 `0x10c000`。
6. 将 loader 写到文件 `[0x2a4e0,0x2a7b8)`，不足部分补零。修改运行地址 `0x1d4fc`（文件 `0x1d6fc`）的一条 B 指令跳到 `boot_hook`，检查被替换指令为 `0xe92d4ff0`。
7. 文件 `0x218c4` 的 12 字节时间戳由 `202505201029` 更新为 `202611130001`。
8. 生成完整 2 MiB `permanent.raw.bin`；SD 升级 bin 取前 `0x1e0000` 字节。命名 `JH_5408{timestamp}_{sum(sd_bytes) & 0xffffffff:08X}.bin`，得到 `0F14583C`。

已有前三步产物时，可单独执行打包：

```powershell
python tools/arm/pack.py --out build/arm
```

构建链没有复制 SD 卡或触发升级的代码；RAM 测试只临时替换读取入口，不提供 Flash 写入或擦除命令。
