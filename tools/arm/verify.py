"""Offline ARM boot, relocation, failure and RAM-shadow verification.
CPU/peripheral calls are mocked; this is not full camera or Flash emulation.
"""
import argparse
import json
import struct
from pathlib import Path
from unicorn import Uc, UC_ARCH_ARM, UC_MODE_ARM, UC_HOOK_CODE
from unicorn.arm_const import (UC_CPU_ARM_TI925T, UC_ARM_REG_R0, UC_ARM_REG_R1,
    UC_ARM_REG_R12, UC_ARM_REG_SP, UC_ARM_REG_LR, UC_ARM_REG_PC, UC_ARM_REG_CPSR)
from common import ROOT, BASE_PATH, LINK, FLASH, require, u32, json_write, output_dir
from ram_test import artifacts, verify_shadow, PATCHES

def session(out, base, failure=None):
    m, native, payload, loader = artifacts(out, BASE_PATH)
    raw = (out / "permanent.raw.bin").read_bytes()
    u = Uc(UC_ARCH_ARM, UC_MODE_ARM)
    u.ctl_set_cpu_model(UC_CPU_ARM_TI925T)
    u.mem_map(0, 0x2000000)
    u.mem_write(0, raw[0x200:])
    u.mem_write(0x10af30, bytes(0xa3820))
    allocations, reads, freed, clock = [], [], [], [0]
    def io(u, address, size, data):
        if address in (0x51c, 0x544):
            n = u.reg_read(UC_ARM_REG_R0)
            pointer = base if address == 0x51c else 0x500000
            require(n == (len(payload) if address == 0x51c else 65536), "Unexpected allocation size")
            if address == 0x51c:
                require(u.reg_read(UC_ARM_REG_R1) == 32, "Unexpected alignment")
            if failure == "allocation" and address == 0x51c:
                pointer = 0
            if failure == "lut" and address == 0x544:
                pointer = 0
            if pointer:
                u.mem_write(pointer-16, b"\xa5"*16 + b"\xcc"*n + b"\x5a"*16)
                allocations.append((pointer, n))
            u.reg_write(UC_ARM_REG_R0, pointer)
        elif address == 0x119c:
            off, dest = u.reg_read(UC_ARM_REG_R0), u.reg_read(UC_ARM_REG_R1)
            require(FLASH <= off < FLASH+len(payload) and off % 256 == 0 and dest == base+off-FLASH,
                    "Unexpected SPI read")
            reads.append(off)
            page = raw[off:off+256]
            if failure == "checksum" and off == FLASH:
                page = bytes([page[0] ^ 1]) + page[1:]
            u.mem_write(dest, page)
            u.reg_write(UC_ARM_REG_R0, 0xffffffff if failure == "read" else 0)
        elif address == 0x560:
            freed.append(u.reg_read(UC_ARM_REG_R0))
        else:
            clock[0] += 1
            u.reg_write(UC_ARM_REG_R0, clock[0])
        u.reg_write(UC_ARM_REG_PC, u.reg_read(UC_ARM_REG_LR))
    for address in (0x51c, 0x544, 0x119c, 0x560, 0x906b8):
        u.hook_add(UC_HOOK_CODE, io, begin=address, end=address)
    if failure == "profile":
        u.mem_write(0x6e2dc, bytes(4))
    return u, m, native, allocations, reads, freed

def boot(u, m):
    registers = {r: 0xa5000000+i for i, r in enumerate(range(UC_ARM_REG_R0, UC_ARM_REG_R12+1))}
    for r, value in registers.items():
        u.reg_write(r, value)
    u.reg_write(UC_ARM_REG_CPSR, 0xa0000013)
    u.reg_write(UC_ARM_REG_SP, 0x1e00000)
    u.reg_write(UC_ARM_REG_LR, 0x1f00000)
    stop = m["photo_hook_runtime"] + 4
    u.emu_start(m["photo_hook_runtime"], stop, count=100000000)
    require(u.reg_read(UC_ARM_REG_PC) == stop, "Boot instruction budget exceeded")
    require(u.reg_read(UC_ARM_REG_SP) == 0x1e00000-36, "Displaced push/SP mismatch")
    require(all(u.reg_read(r) == value for r, value in registers.items()), "Boot register corruption")
    require(u.reg_read(UC_ARM_REG_LR) == 0x1f00000 and
            u.reg_read(UC_ARM_REG_CPSR) & 0xf0000000 == 0xa0000000, "Boot flags/LR corruption")

def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--out", type=Path, default=ROOT / "build/arm")
    a = ap.parse_args()
    out = output_dir(a.out)
    m, _, payload, _ = artifacts(out, BASE_PATH)
    tested = []
    for base in (0x240000, 0x350000, 0x600000):
        u, m, native, allocations, reads, freed = session(out, base)
        boot(u, m)
        require(u32(bytes(u.mem_read(m["loader_symbols"]["installed"], 4))) == base, "Installed pointer mismatch")
        require(allocations == [(base, len(payload)), (0x500000, 65536)] and not freed, "Allocation lifetime mismatch")
        state = base + m["payload_symbols"]["state_storage"] - LINK
        require(u32(bytes(u.mem_read(state, 4))) == 0x38585052, "Plugin init state mismatch")
        for off in m["relocations"]:
            require(u32(bytes(u.mem_read(base+off, 4))) == u32(payload, off)+base-LINK, "ABS32 relocation mismatch")
        for p, n in allocations:
            require(bytes(u.mem_read(p-16, 16)) == b"\xa5"*16 and bytes(u.mem_read(p+n, 16)) == b"\x5a"*16,
                    "Allocation guard overwritten")
        before = len(allocations), len(reads)
        boot(u, m)
        require(before == (len(allocations), len(reads)), "Repeated entry allocated/read again")
        tested.append(hex(base))
    failures = ("allocation", "read", "checksum", "profile", "lut")
    for failure in failures:
        u, m, native, allocations, reads, freed = session(out, 0x240000, failure)
        saved = {address: bytes(u.mem_read(address, 4)) for address in PATCHES}
        boot(u, m)
        require(u32(bytes(u.mem_read(m["loader_symbols"]["installed"], 4))) == 0, "Failure recorded a live payload")
        require(all(bytes(u.mem_read(address, 4)) == old for address, old in saved.items()), "Failure changed native hooks")
        require(freed == ([] if failure == "allocation" else [0x240000]), "Failure leaked/freed wrong payload")
    result = dict(relocated_bases=tested, relocation_count=len(m["relocations"]),
                  repeated_boot="no new allocations/reads", failure_cases=list(failures),
                  boot_register_flags_stack="preserved", guards=True,
                  ram_shadow=verify_shadow(payload), device_io=False, flash_writes=False)
    json_write(out / "verification.json", result)
    print(json.dumps(result, indent=2))

if __name__ == "__main__":
    main()
