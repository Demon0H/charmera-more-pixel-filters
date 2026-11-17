"""Reconstructed RAM-shadow test of the permanent loader, not an SD updater.
Default: offline shadow-stub emulation. Live mode requires three explicit flags.
"""
import argparse
import json
import struct
from pathlib import Path
from common import (ROOT, BASE_PATH, LINK, WORKER, FLASH, elf, base_image, require,
                    u32, sha, arm_branch, json_write, output_dir)
from bridge import Bridge, ENTRY, COOKIE

PATCHES = [
    0x1dc70, 0x1dcfc, 0x6df94, 0x6e428, 0x160dc, 0x6e2dc,
    0x15eb8, 0x1dd38, 0x6dfb4, 0x6dfc0, 0x162e0, 0x160e4,
]
SPI, KEEPALIVE = 0x119c, 0x7a68

def assemble(source, address):
    from keystone import Ks, KS_ARCH_ARM, KS_MODE_ARM
    return bytes(Ks(KS_ARCH_ARM, KS_MODE_ARM).asm(source, addr=address)[0])

def shadow_code(address, shadow, count):
    return assemble("""
        ldr r2,=%d; cmp r0,r2; blo native;
        ldr r3,=%d; cmp r0,r3; bhi native;
        tst r0,#255; bne native; sub r0,r0,r2; ldr r2,=%d; add r0,r0,r2;
        mov r2,#64; copy: ldr r3,[r0],#4; str r3,[r1],#4;
        subs r2,r2,#1; bne copy; mov r0,#0; bx lr;
        native: push {r3,r4,r5,lr}; ldr pc,=0x11a0
    """ % (FLASH, FLASH + count - 256, shadow), address)

def verify_shadow(payload):
    from unicorn import Uc, UC_ARCH_ARM, UC_MODE_ARM
    from unicorn.arm_const import (UC_CPU_ARM_TI925T, UC_ARM_REG_R0, UC_ARM_REG_R1,
                                  UC_ARM_REG_SP, UC_ARM_REG_LR, UC_ARM_REG_PC)
    address, shadow, dest, stop = 0x303a00, 0x600000, 0x700000, 0x1f00000
    u = Uc(UC_ARCH_ARM, UC_MODE_ARM)
    u.ctl_set_cpu_model(UC_CPU_ARM_TI925T)
    u.mem_map(0, 0x2000000)
    code = shadow_code(address, shadow, len(payload))
    u.mem_write(address, code)
    u.mem_write(shadow, payload)
    for off in range(0, len(payload), 256):
        u.mem_write(dest - 16, b"\xa5" * 16 + bytes(256) + b"\x5a" * 16)
        for r, v in ((UC_ARM_REG_R0, FLASH + off), (UC_ARM_REG_R1, dest),
                     (UC_ARM_REG_SP, 0x1e00000), (UC_ARM_REG_LR, stop)):
            u.reg_write(r, v)
        u.emu_start(address, stop, count=10000)
        require(u.reg_read(UC_ARM_REG_PC) == stop and bytes(u.mem_read(dest, 256)) == payload[off:off+256],
                "SPI shadow copy failed")
        require(bytes(u.mem_read(dest-16, 16)) == b"\xa5"*16 and bytes(u.mem_read(dest+256, 16)) == b"\x5a"*16,
                "SPI shadow guard overwritten")
    for off in (FLASH - 256, FLASH + len(payload), FLASH + 1):
        u.reg_write(UC_ARM_REG_R0, off)
        u.reg_write(UC_ARM_REG_SP, 0x1e00000)
        u.emu_start(address, 0x11a0, count=10000)
        require(u.reg_read(UC_ARM_REG_PC) == 0x11a0 and u.reg_read(UC_ARM_REG_SP) == 0x1e00000 - 16,
                "Native SPI fallback failed")
    return dict(shadow_pages=len(payload)//256, native_fallback_cases=3, buffer_guards=True, device_io=False)

def artifacts(out, base_path):
    m = json.loads((out / "manifest.json").read_text(encoding="utf-8"))
    raw = (out / "permanent.raw.bin").read_bytes()
    payload, loader = (out / "payload.bin").read_bytes(), (out / "loader.bin").read_bytes()
    address, loader_body, loader_symbols, _ = elf((out / "loader.elf").read_bytes())
    pbase, _, payload_symbols, _ = elf((out / "payload.elf").read_bytes())
    require(address == WORKER and pbase == LINK and loader == loader_body and
            loader_symbols == m["loader_symbols"] and payload_symbols == m["payload_symbols"],
            "Build ELF/manifest mismatch")
    require(len(payload) == m["payload_bytes"] and len(loader) == m["loader_bytes"] and
            sha(raw) == m["raw_sha256"] and raw[FLASH:FLASH+len(payload)] == payload and
            raw[WORKER+0x200:WORKER+0x200+len(loader)] == loader, "Build artifact mismatch")
    return m, base_image(base_path), payload, loader

def device(out, base_path, drive):
    m, native, payload, loader = artifacts(out, base_path)
    verify_shadow(payload)  # Must pass before even opening a USB handle.
    r = Bridge(drive)
    result = dict(flash_writes=False, sd_writes=False, live_test_reconstructed=True)
    arena = shadow = installed = 0
    worker_saved = reader_saved = None
    success, cleanup_errors = False, []
    scratch = meta = spi_stub = 0
    original_patches = {a: u32(native, a + 0x200) for a in PATCHES}

    def cleanup(name, operation):
        try:
            operation()
        except Exception as error:
            cleanup_errors.append(name + ": " + str(error))

    def free(pointer):
        r.upload(scratch, assemble("push {r4,lr}; ldr r0,=%d; bl #0x560; mov r0,#0; pop {r4,pc}" % pointer, scratch))
        require(r.rpc(scratch) == 0, "RAM allocation release failed")

    try:
        # A clean, matching bridge-only boot is required: never detach an unknown plugin.
        for a, value in original_patches.items():
            require(r.word(a) == value, "Active/foreign camera hooks at %s; cold boot matching bridge-only firmware first" % hex(a))
        require(r.words(ENTRY, 44) == native[ENTRY+0x200:ENTRY+0x200+44], "F001 handler mismatch")
        require(r.words(WORKER, len(loader)) == native[WORKER+0x200:WORKER+0x200+len(loader)], "Worker mismatch")
        require(r.word(SPI) == 0xe92d4038 and r.word(KEEPALIVE) == 0x0586705c, "SPI/USB profile mismatch")
        for a in [*PATCHES, SPI, KEEPALIVE]:
            r.allow(a, 4)
        r.allow(WORKER, len(loader))
        arena = r.allocate_arena(native[ENTRY+0x200:ENTRY+0x200+44])
        result["arena"] = arena
        scratch, meta, spi_stub = arena+0x3c00, arena+0x280, arena+0x3a00
        require(r.words(arena, 16) == COOKIE, "Lost RAM arena ownership")
        r.upload(scratch, assemble("push {r4,lr}; ldr r0,=%d; mov r1,#32; bl #0x51c; "
                                  "ldr r1,=%d; str r0,[r1]; mov r0,#56; pop {r4,pc}" % (len(payload), meta), scratch))
        require(r.rpc(scratch) == 0x38, "Shadow allocator helper failed")
        shadow = r.word(meta)
        require(0x20a2b8 <= shadow <= 0x800000-len(payload) and shadow % 32 == 0, "Invalid RAM shadow allocation")
        r.allow(shadow, len(payload))
        r.upload(shadow, payload)
        r.upload(spi_stub, shadow_code(spi_stub, shadow, len(payload)))
        worker_saved = r.words(WORKER, len(loader))
        reader_saved = r.word(SPI)
        r.upload(WORKER, loader)
        r.write_word(SPI, u32(arm_branch(SPI, spi_stub)), reader_saved)
        require(r.rpc(m["loader_symbols"]["boot_load"]) == 0x38, "Permanent loader returned failure")
        installed = r.word(m["loader_symbols"]["installed"])
        require(0x20a2b8 <= installed <= 0x800000-len(payload) and installed % 32 == 0, "Invalid relocated payload")
        symbols = {k: v-LINK+installed if LINK <= v < LINK+len(payload) else v
                   for k, v in m["payload_symbols"].items()}
        require(r.rpc(symbols["plugin_benchmark"]) == 0x38, "On-camera plugin benchmark failed")
        state = symbols["state_storage"]
        stats = struct.unpack("<34I", r.words(state, 136))
        require(stats[0] == 0x38585052 and stats[4] and not stats[5], "Plugin state/preview workspace mismatch")
        r.write_word(KEEPALIVE, 0x0586505c, 0x0586705c)
        result.update(loader_executed_on_camera=True, spi_source="RAM shadow",
                      payload=installed, state=state, plugin_symbols=symbols,
                      benchmark_ticks=dict(teal=stats[28], moss=stats[29], green=stats[31]),
                      lifecycle="RAM hooks active until power cycle; 16 KiB test arena reclaimed on reboot")
        success = True
    finally:
        # Restore each temporary resource even if a previous cleanup step fails.
        if reader_saved is not None:
            cleanup("SPI restore", lambda: r.write_word(SPI, reader_saved, r.word(SPI)))
        if worker_saved is not None:
            cleanup("worker restore", lambda: r.upload(WORKER, worker_saved))
        if not success and arena:
            for a, old in original_patches.items():
                cleanup("hook restore " + hex(a), lambda a=a, old=old: r.write_word(a, old, r.word(a)))
            cleanup("USB restore", lambda: r.write_word(KEEPALIVE, 0x0586705c, r.word(KEEPALIVE)))
            # Unknown allocations are intentionally left for cold boot, never guessed/freed.
        if shadow and 0x20a2b8 <= shadow <= 0x800000-len(payload) and shadow % 32 == 0 and scratch:
            cleanup("shadow free", lambda: free(shadow))
        result.update(success=success and not cleanup_errors, cleanup_errors=cleanup_errors,
                      native_spi_reader_restored=(reader_saved is not None and not any("SPI restore" in e for e in cleanup_errors)),
                      worker_restored=(worker_saved is not None and not any("worker restore" in e for e in cleanup_errors)))
        r.close()
        json_write(out / "ram-test-write-log.json", r.log)
        json_write(out / "ram-test-result.json", result)
    require(not cleanup_errors, "Cleanup incomplete; power cycle camera. " + "; ".join(cleanup_errors))
    return result

def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--out", type=Path, default=ROOT / "build/arm")
    ap.add_argument("--base", type=Path, default=BASE_PATH)
    ap.add_argument("--device", action="store_true")
    ap.add_argument("--drive", help="Explicit camera SD-mode drive letter, e.g. D:")
    ap.add_argument("--confirm-ram-test", action="store_true")
    a = ap.parse_args()
    out = output_dir(a.out)
    _, _, payload, _ = artifacts(out, a.base)
    result = verify_shadow(payload)
    if a.device:
        require(a.drive and a.confirm_ram_test, "Live test requires --device --drive X: --confirm-ram-test")
        result = device(out, a.base, a.drive)
    print(json.dumps(result, indent=2))

if __name__ == "__main__":
    main()
