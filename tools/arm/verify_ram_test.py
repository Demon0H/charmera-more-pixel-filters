"""Exercise ram_test.device against an ARM RAM/SCSI simulator, without USB.
Mocks the transport, heap and ticks, but runs the actual helper/loader/plugin ARM.
Also injects an interrupted SPI-hook write and checks the cleanup paths.
"""
import argparse
import shutil
import struct
from pathlib import Path
from unicorn import Uc, UC_ARCH_ARM, UC_MODE_ARM, UC_HOOK_CODE
from unicorn.arm_const import (UC_CPU_ARM_TI925T, UC_ARM_REG_R0, UC_ARM_REG_R1,
                              UC_ARM_REG_PC, UC_ARM_REG_LR, UC_ARM_REG_SP)
from common import ROOT, BASE_PATH, WORKER, base_image, require, u32, json_write, output_dir
from bridge import Bridge, ENTRY, F001
import ram_test

class SimulatedBridge(Bridge):
    fail_spi_write = False
    fail_benchmark = False
    instances = []

    def __init__(self, drive):
        self.log, self.allowed, self.h = [], set(), None
        self.u = Uc(UC_ARCH_ARM, UC_MODE_ARM)
        self.u.ctl_set_cpu_model(UC_CPU_ARM_TI925T)
        self.u.mem_map(0, 0x2000000)
        self.native = base_image()
        self.u.mem_write(0, self.native[0x200:])
        self.u.mem_write(0x10af30, bytes(0xa3820))
        self.u.mem_write(0x10b048, struct.pack("<II", 0x20a2b8, 0x800000))
        self.aligned, self.freed, self.clock = [], [], 0
        self.injected = False
        def host(u, address, size, data):
            n = u.reg_read(UC_ARM_REG_R0)
            if address == 0x51c:
                require(u.reg_read(UC_ARM_REG_R1) == 32, "Simulation alignment mismatch")
                pointer = 0x320000 if not self.aligned else 0x340000
                self.aligned.append(pointer)
                u.reg_write(UC_ARM_REG_R0, pointer)
            elif address == 0x544:
                require(n in (0x4000, 65536, 0x110000), "Simulation unknown malloc")
                pointer = {0x4000:0x300000, 65536:0x500000, 0x110000:0x380000}[n]
                u.reg_write(UC_ARM_REG_R0, pointer)
            elif address == 0x560:
                self.freed.append(n)
            else:
                self.clock += 1
                u.reg_write(UC_ARM_REG_R0, self.clock)
            u.reg_write(UC_ARM_REG_PC, u.reg_read(UC_ARM_REG_LR))
        for address in (0x51c, 0x544, 0x560, 0x906b8):
            self.u.hook_add(UC_HOOK_CODE, host, begin=address, end=address)
        self.instances.append(self)

    def close(self):
        pass

    def word(self, address):
        require(address % 4 == 0 and 0 <= address <= 0x2000000-4, "Simulation invalid RAM read")
        return u32(bytes(self.u.mem_read(address, 4)))

    def command(self, cdb, size, outgoing=None):
        if outgoing is not None:
            address = int.from_bytes(cdb[2:6], "big")
            require(cdb[:2] == b"\xfd\x2a" and size == 4 and address in self.allowed, "Simulation unauthorized write")
            self.u.mem_write(address, outgoing[::-1])
            self.u.ctl_remove_cache(address, address+4)
            if self.fail_spi_write and address == ram_test.SPI and not self.injected:
                self.injected = True
                raise RuntimeError("Injected USB interruption after SPI-hook write")
            return bytes(size)
        require(cdb == F001 and size == 1, "Simulation unexpected command")
        if self.word(ENTRY+4) == 0xe3a00000:
            return b"\0"
        instruction = self.word(ENTRY+4)
        stop = ENTRY+16 if instruction == 0xe3a00901 else ENTRY+8
        self.u.reg_write(UC_ARM_REG_SP, 0x1e00000-8)
        self.u.reg_write(UC_ARM_REG_LR, 0x1f00000)
        self.u.emu_start(ENTRY+4, stop, count=1000000000)
        require(self.u.reg_read(UC_ARM_REG_PC) == stop, "Simulation F001 budget exceeded at " + hex(self.u.reg_read(UC_ARM_REG_PC)))
        if self.fail_benchmark and stop == ENTRY+8:
            displacement = instruction & 0xffffff
            if displacement & 0x800000:
                displacement -= 0x1000000
            target = ENTRY+12+displacement*4
            if 0x340000 <= target < 0x344000:
                raise RuntimeError("Injected failure after benchmark and installed camera hooks")
        return bytes([self.u.reg_read(UC_ARM_REG_R0) & 255])

def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--out", type=Path, default=ROOT / "build/arm")
    a = ap.parse_args()
    out = output_dir(a.out)
    ram_test.artifacts(out, BASE_PATH)
    saved = ram_test.Bridge
    results = []
    try:
        ram_test.Bridge = SimulatedBridge
        for case, spi_failure, benchmark_failure in (("successful_attach", False, False),
                ("interrupted_spi_hook", True, False), ("interrupted_after_attach", False, True)):
            failure = spi_failure or benchmark_failure
            target = output_dir(out / ("simulated-" + case))
            for name in ("manifest.json", "permanent.raw.bin", "payload.bin", "loader.bin", "loader.elf", "payload.elf"):
                shutil.copyfile(out / name, target / name)
            SimulatedBridge.fail_spi_write = spi_failure
            SimulatedBridge.fail_benchmark = benchmark_failure
            caught = None
            try:
                report = ram_test.device(target, BASE_PATH, "SIMULATED")
            except RuntimeError as error:
                caught = str(error)
            require((caught is not None) == failure, "Unexpected simulated device result")
            r = SimulatedBridge.instances[-1]
            m, native, _, loader = ram_test.artifacts(out, BASE_PATH)
            require(r.words(ENTRY, 44) == native[ENTRY+0x200:ENTRY+0x200+44], "F001 not restored")
            require(r.word(ram_test.SPI) == u32(native, ram_test.SPI+0x200), "SPI reader not restored")
            require(r.words(WORKER, len(loader)) == native[WORKER+0x200:WORKER+0x200+len(loader)], "Worker not restored")
            require(0x320000 in r.freed, "RAM shadow not freed")
            if failure:
                require(all(r.word(addr) == u32(native, addr+0x200) for addr in ram_test.PATCHES), "Rollback changed camera hooks")
                require(r.word(ram_test.KEEPALIVE) == 0x0586705c, "USB keepalive not restored")
            else:
                require(r.word(ram_test.KEEPALIVE) == 0x0586505c, "USB keepalive missing")
                require(report["success"] and report["payload"] == 0x340000, "Payload attachment failed")
            # Never present a simulated result as evidence from a real camera.
            json_write(target / "ram-test-result.json", dict(simulated=True, device_io=False, outcome="interrupted" if failure else "attached",
                                                           physical_camera_test=False, caught=caught))
            results.append(dict(case=case,
                                writes=len(r.log), f001_restored=True, spi_restored=True,
                                worker_restored=True, shadow_freed=True, camera_hooks_rolled_back=failure))
    finally:
        ram_test.Bridge = saved
    result = dict(cases=results, device_io=False, flash_writes=False, peripherals="mocked")
    json_write(out / "ram-simulation-verification.json", result)
    print(result)

if __name__ == "__main__":
    main()
