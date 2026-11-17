"""Compile the historical non-permanent plugin variant for an owned RAM arena.
This only compiles; ram_test.py tests the permanent payload and loader instead.
"""
import argparse
import json
import os
from pathlib import Path
from build import compiler, compile_c, HERE
from common import ROOT, elf, require, output_dir, json_write

def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--arena", type=lambda s: int(s, 0), required=True, help="Actual owned 16 KiB allocation address")
    ap.add_argument("--zig", default=os.environ.get("ZIG", "zig"))
    ap.add_argument("--out", type=Path, default=ROOT / "build/ram-plugin")
    a = ap.parse_args()
    require(0x20a2b8 <= a.arena <= 0x800000 - 0x4000 and a.arena % 4 == 0, "Invalid arena range")
    out = output_dir(a.out)
    state, link = a.arena + 0x80, a.arena + 0x800
    zig, _, _ = compiler(a.zig)
    commands = []
    script = out / "plugin.ld"
    script.write_text("PLUGIN_LINK = %d;\n" % link + (HERE / "ram_plugin.ld").read_text(encoding="utf-8"), encoding="utf-8")
    compile_c(zig, out, "plugin", script,
              ["-Wl,--entry=plugin_init", "-DPLUGIN_STATE=%d" % state],
              ["retro_fast.c", "retro_camera_plugin.c"], commands)
    address, body, symbols, _ = elf((out / "plugin.elf").read_bytes())
    require(address == link and len(body) < 0x2c00, "RAM plugin exceeds historical arena layout")
    (out / "plugin.bin").write_bytes(body)
    report = dict(PLUGIN_STATE=state, PLUGIN_LINK=link, arena=a.arena, arena_bytes=0x4000,
                  state_bytes=136, bytes=len(body), symbols=symbols, commands=commands, device_io=False)
    json_write(out / "manifest.json", report)
    print(json.dumps(report, indent=2))

if __name__ == "__main__":
    main()
