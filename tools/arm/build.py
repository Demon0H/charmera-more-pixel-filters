"""Rebuild the published firmware using Zig 0.13.0. Never opens a device."""
import argparse
import json
import os
import shutil
import subprocess
import sys
from pathlib import Path
from common import (ROOT, BASE_PATH, TARGET_PATH, TARGET_SHA, LINK, DELTA, RELEASE_STAMP,
                    require, sha, json_write, output_dir)
from generate_payload import generate
from pack import pack

FLAGS = [
    "cc", "-target", "arm-freestanding-eabi", "-mcpu=arm7tdmi", "-marm",
    "-Oz", "-g", "-fno-lto", "-std=c11", "-Wall", "-Wextra", "-Werror",
    "-ffreestanding", "-ffunction-sections", "-fdata-sections", "-fno-builtin",
    "-fno-stack-protector", "-fno-unwind-tables", "-fno-asynchronous-unwind-tables",
    "-nostdlib", "-Wl,--build-id=none", "-Wl,--gc-sections",
]
HERE = Path(__file__).resolve().parent

def compiler(executable):
    executable = shutil.which(str(executable)) or str(Path(executable).resolve())
    version = subprocess.check_output([executable, "version"], text=True).strip()
    require(version == "0.13.0", "Byte-exact build requires Zig 0.13.0, got " + version)
    details = subprocess.check_output([executable, "cc", "--version"], text=True).strip()
    return executable, version, details

def compile_c(zig, out, name, script, flags, sources, commands):
    command = [zig, *FLAGS, "-T", str(script), *flags,
               *[str(ROOT / "src" / src) for src in sources], "-o", str(out / (name + ".elf"))]
    commands.append(command)
    print("Compiling " + name, flush=True)
    subprocess.run(command, check=True)

def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--zig", default=os.environ.get("ZIG", "zig"), help="Path to Zig 0.13.0 executable")
    ap.add_argument("--out", type=Path, default=ROOT / "build/arm")
    ap.add_argument("--base", type=Path, default=BASE_PATH)
    ap.add_argument("--stamp", default=RELEASE_STAMP)
    ap.add_argument("--allow-different", action="store_true", help="Permit development output differing from the release")
    a = ap.parse_args()
    out = output_dir(a.out)
    zig, version, details = compiler(a.zig)
    commands = []
    script = (HERE / "payload.ld").read_text(encoding="utf-8")
    marker = "\n  . = 65536;"
    require(script.count(marker) == 1, "Unexpected linker template")
    low, high = out / "payload.ld", out / "payload-relocation-check.ld"
    low.write_text(script, encoding="utf-8")
    high.write_text(script.replace(marker, "\n  . = %d;" % (LINK + DELTA)), encoding="utf-8")
    sources = ["retro_fast.c", "retro_camera_plugin.c"]
    flags = ["-DPERMANENT_PAYLOAD=1", "-Wl,--entry=permanent_entry"]
    compile_c(zig, out, "payload", low, flags, sources, commands)
    compile_c(zig, out, "payload-relocation-check", high, flags, sources, commands)
    constants, symbols, relocs = generate(out / "payload.elf", out / "payload-relocation-check.elf", out)
    loader_ld = out / "loader.ld"
    loader_ld.write_text((HERE / "loader.ld").read_text(encoding="utf-8"), encoding="utf-8")
    compile_c(zig, out, "loader", loader_ld,
              ["-Wl,--entry=boot_hook", *["-D%s=%d" % kv for kv in constants.items()]],
              ["retro_boot_loader.c"], commands)
    report = pack(a.base, out / "payload.bin", out / "loader.elf", constants, out, a.stamp)
    image, expected = (out / report["filename"]).read_bytes(), TARGET_PATH.read_bytes()
    different = [i for i, (x, y) in enumerate(zip(image, expected)) if x != y]
    report.update(payload_symbols=symbols, relocations=relocs,
                  relocation_method="Two final links; only exact ABS32 +0x100000 word differences accepted",
                  plugin_state={"permanent": "state_storage is serialized and relocated inside the payload",
                                "link_address": symbols["state_storage"],
                                "offset": symbols["state_storage"] - LINK,
                                "PLUGIN_STATE": "Not defined with PERMANENT_PAYLOAD=1; see build_ram.py"},
                  compiler=dict(zig_version=version, cc_version=details), commands=commands,
                  source_sha256={p.name: sha(p.read_bytes()) for p in sorted((ROOT / "src").glob("*")) if p.is_file()},
                  reference_sha256=TARGET_SHA, reference_hash_verified=sha(expected) == TARGET_SHA,
                  byte_identical=(image == expected), different_bytes=len(different) + abs(len(image) - len(expected)),
                  first_differences=[hex(i) for i in different[:16]], device_io=False)
    json_write(out / "manifest.json", report)
    json_write(out / "commands.json", commands)
    print(json.dumps({k: report[k] for k in ("filename", "sha256", "byte_identical", "different_bytes")}, indent=2))
    require(report["reference_hash_verified"], "Repository reference firmware changed unexpectedly")
    require(a.allow_different or report["byte_identical"],
            "Output differs from the published firmware; inspect manifest.json. Use --allow-different for development.")

if __name__ == "__main__":
    try:
        main()
    except (ValueError, OSError, subprocess.CalledProcessError) as error:
        sys.exit(str(error))
