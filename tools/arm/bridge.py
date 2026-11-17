"""Windows SPTI bridge, RAM-only write allowlist. No Flash erase/write API.
Reconstructed from camera_memory_reader.py and probe_ram_instruction.py.
Importing this module never opens a device.
"""
import ctypes as C
from ctypes import wintypes as W
import os
import re
import struct
from common import require, arm_branch, u32

ENTRY, ARENA_SIZE = 0x2a614, 0x4000
COOKIE = b"CHARMERA-RAM-V1\0"
F001 = b"\xf0\x01" + bytes(12) + b"GP"

class SPT(C.Structure):
    _fields_ = [
        ("Length", W.USHORT), ("ScsiStatus", C.c_ubyte), ("PathId", C.c_ubyte),
        ("TargetId", C.c_ubyte), ("Lun", C.c_ubyte), ("CdbLength", C.c_ubyte),
        ("SenseInfoLength", C.c_ubyte), ("DataIn", C.c_ubyte), ("DataTransferLength", W.ULONG),
        ("TimeOutValue", W.ULONG), ("DataBuffer", C.c_void_p), ("SenseInfoOffset", W.ULONG),
        ("Cdb", C.c_ubyte * 16),
    ]

class Packet(C.Structure):
    _fields_ = [("spt", SPT), ("sense", C.c_ubyte * 32)]

class Bridge:
    def __init__(self, drive):
        require(os.name == "nt", "Live RAM testing requires Windows")
        require(re.fullmatch(r"[A-Za-z]:", drive) is not None, "Use an explicit camera drive, e.g. D:")
        self.log, self.allowed, self.h = [], set(), None
        self.k = C.WinDLL("kernel32", use_last_error=True)
        self.k.CreateFileW.argtypes = [W.LPCWSTR, W.DWORD, W.DWORD, C.c_void_p, W.DWORD, W.DWORD, W.HANDLE]
        self.k.CreateFileW.restype = W.HANDLE
        self.k.DeviceIoControl.argtypes = [W.HANDLE, W.DWORD, C.c_void_p, W.DWORD, C.c_void_p,
                                           W.DWORD, C.POINTER(W.DWORD), C.c_void_p]
        self.k.DeviceIoControl.restype = W.BOOL
        self.k.CloseHandle.argtypes = [W.HANDLE]
        self.h = self.k.CreateFileW("\\\\.\\" + drive.upper(), 0xc0000000, 3, None, 3, 0, None)
        if self.h == C.c_void_p(-1).value:
            self.h = None
            raise OSError(C.get_last_error(), "Cannot open camera volume")
        try:
            require(self.command(bytes.fromhex("120000002400"), 36)[8:36] ==
                    b"GENPLUS USB-MSDC DISK A 1.00", "Camera INQUIRY mismatch")
            require(self.command(b"\xf0\xf0" + bytes(12) + b"GP", 2) == b"GP", "Handshake failed")
            require(self.word(0) == 0xe59ff018 and self.word(0x2a9a0) == 0xe3510001,
                    "Expected the matching installed RAM debug bridge")
        except BaseException:
            self.close()
            raise

    def close(self):
        if self.h is not None:
            self.k.CloseHandle(self.h)
            self.h = None

    def command(self, cdb, size, outgoing=None):
        require(0 < len(cdb) <= 16 and 0 < size <= 16384, "Invalid SPTI transfer")
        if outgoing is not None:
            require(cdb[:2] == b"\xfd\x2a" and len(cdb) == 16 and size == len(outgoing) == 4,
                    "Only bounded RAM word writes are supported")
            address = int.from_bytes(cdb[2:6], "big")
            require(address in self.allowed, "Write outside explicit RAM allowlist")
        else:
            require(cdb == bytes.fromhex("120000002400") or
                    cdb in (F001, b"\xf0\xf0" + bytes(12) + b"GP") or
                    (len(cdb) == 16 and cdb[:2] == b"\xfd\x28" and size == 4 and cdb[6:] == bytes(8) + b"GP"),
                    "Unsupported command")
        buf = C.create_string_buffer(size)
        if outgoing is not None:
            C.memmove(buf, outgoing, size)
        packet = Packet()
        s = packet.spt
        s.Length, s.CdbLength, s.SenseInfoLength = C.sizeof(SPT), len(cdb), 32
        s.DataIn, s.DataTransferLength, s.TimeOutValue = int(outgoing is None), size, 3
        s.DataBuffer, s.SenseInfoOffset = C.addressof(buf), Packet.sense.offset
        s.Cdb[:len(cdb)] = cdb
        returned = W.DWORD()
        ok = self.k.DeviceIoControl(self.h, 0x4d014, C.byref(packet), C.sizeof(packet),
                                    C.byref(packet), C.sizeof(packet), C.byref(returned), None)
        if not ok or s.ScsiStatus or s.DataTransferLength != size:
            raise RuntimeError("USB command failed: Win32=%d SCSI=%d length=%d sense=%s" %
                               (0 if ok else C.get_last_error(), s.ScsiStatus,
                                s.DataTransferLength, bytes(packet.sense).hex()))
        return buf.raw

    def word(self, address):
        require(address % 4 == 0 and 0 <= address <= 0x2000000 - 4, "Invalid RAM read")
        return int.from_bytes(self.command(b"\xfd\x28" + address.to_bytes(4, "big") + bytes(8) + b"GP", 4), "big")

    def words(self, address, size):
        require(size % 4 == 0, "RAM word reads must be aligned")
        return b"".join(struct.pack("<I", self.word(a)) for a in range(address, address + size, 4))

    def allow(self, address, size):
        require(address % 4 == 0 and size % 4 == 0 and 0 <= address <= 0x2000000 - size,
                "Invalid RAM write region")
        self.allowed.update(range(address, address + size, 4))

    def write_word(self, address, value, expected):
        require(address in self.allowed and self.word(address) == expected, "RAM pre-write value mismatch at " + hex(address))
        record = dict(address=address, before=expected, value=value)
        self.log.append(record)
        self.command(b"\xfd\x2a" + address.to_bytes(4, "big") + bytes(8) + b"GP",
                     4, value.to_bytes(4, "big"))
        record["verified"] = self.word(address) == value
        require(record["verified"], "RAM readback mismatch")

    def upload(self, address, data):
        data += bytes(-len(data) % 4)
        require(all(a in self.allowed for a in range(address, address + len(data), 4)),
                "Upload outside owned RAM")
        for off in range(0, len(data), 4):
            self.write_word(address + off, u32(data, off), self.word(address + off))
        require(self.words(address, len(data)) == data, "RAM upload mismatch")

    def rpc(self, target):
        require(self.word(ENTRY + 4) == 0xe3a00000, "F001 is already patched")
        value = u32(arm_branch(ENTRY + 4, target, link=True))
        try:
            self.write_word(ENTRY + 4, value, 0xe3a00000)
            return self.command(F001, 1)[0]
        finally:
            current = self.word(ENTRY + 4)
            if current != 0xe3a00000:
                self.write_word(ENTRY + 4, 0xe3a00000, current)

    def allocate_arena(self, original):
        require(self.words(ENTRY, 44) == original, "Original F001 handler mismatch")
        lower, upper = self.word(0x10b048), self.word(0x10b04c)
        require(0x1ae750 <= lower < upper <= 0x2000000, "Heap bounds mismatch")
        # mov r0,#0x4000; bl #0x544; str r0,[pc,#-16]
        trampoline = bytes.fromhex("0109a0e3c857ffeb10000fe5")
        for off in (4, 8, 12):
            self.allow(ENTRY + off, 4)
        try:
            for i in range(3):
                self.write_word(ENTRY + 4 + 4*i, u32(trampoline, 4*i), u32(original, 4 + 4*i))
            self.command(F001, 1)
            arena = self.word(ENTRY + 4)
            require(lower <= arena <= upper - ARENA_SIZE and 0x20a2b8 <= arena <= 0x800000 - ARENA_SIZE and arena % 4 == 0,
                    "Arena allocation failed or outside supported heap")
        finally:
            for off in (12, 8, 4):
                current, old = self.word(ENTRY + off), u32(original, off)
                if current != old:
                    self.write_word(ENTRY + off, old, current)
            require(self.words(ENTRY, 44) == original and self.command(F001, 1) == b"\0", "F001 restore failed")
        self.allow(arena, ARENA_SIZE)
        self.upload(arena, COOKIE)
        return arena
