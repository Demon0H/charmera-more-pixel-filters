"""Shared offline build primitives. Python standard library only."""
import hashlib
import json
import struct
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
BASE_PATH = ROOT / "firmware/bridge/JH_5408202611020010_0F065D54.bin"
TARGET_PATH = ROOT / "firmware/modified/JH_5408202611130001_0F14583C.bin"
BASE_SD_SHA = "af8d0870607bc681ac1f5e858bb827a96255db41bbe9afb3578af33cf6e5cc0d"
BASE_RAW_SHA = "af780ac2dc4ca3a146d6bbdb5670c5f2584f41aa20535d16ad1762cdde1703e9"
TARGET_SHA = "23704722a192371387c69ce5317ab6c28177316e129b317d88db7b3438a95053"
LINK, DELTA = 0x10000, 0x100000
WORKER, WORKER_END, FLASH, HOOK = 0x2a2e0, 0x2a5b8, 0x10c000, 0x1d4fc
STAMP_OFFSET, RELEASE_STAMP = 0x218c4, "202611130001"
SD_SIZE, RAW_SIZE = 0x1e0000, 0x200000

def require(condition, message):
    if not condition:
        raise ValueError(message)

def sha(data):
    return hashlib.sha256(data).hexdigest()

def u32(data, offset=0):
    return struct.unpack_from("<I", data, offset)[0]

def json_write(path, value):
    Path(path).write_text(json.dumps(value, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")

def output_dir(path):
    path = Path(path).resolve()
    require(path != ROOT, "Output must be a separate build directory")
    for protected in ("src", "firmware", "tools", "assets"):
        p = ROOT / protected
        require(path != p and p not in path.parents, "Output overlaps protected repository files")
    path.mkdir(parents=True, exist_ok=True)
    return path

def base_image(path=BASE_PATH):
    data = Path(path).read_bytes()
    if len(data) == SD_SIZE:
        require(sha(data) == BASE_SD_SHA, "Base SD firmware SHA256 mismatch")
        data += b"\xff" * (RAW_SIZE - SD_SIZE)
    require(len(data) == RAW_SIZE and sha(data) == BASE_RAW_SHA, "Base raw firmware SHA256 mismatch")
    return data

def arm_branch(source, target, link=False):
    delta = target - source - 8
    require(delta % 4 == 0 and -(1 << 25) <= delta < (1 << 25), "ARM branch out of range")
    return struct.pack("<I", (0xeb000000 if link else 0xea000000) | ((delta >> 2) & 0xffffff))

def elf(data):
    """Read one allocated PROGBITS section and ELF32 ARM symbols/REL records."""
    require(data[:6] == b"\x7fELF\x01\x01", "Expected ELF32 little endian")
    require(struct.unpack_from("<H", data, 18)[0] == 40, "Expected ARM ELF")
    pos = u32(data, 32)
    size, count, _ = struct.unpack_from("<HHH", data, 46)
    sections = [struct.unpack_from("<10I", data, pos + i * size) for i in range(count)]
    allocated = [(i, s) for i, s in enumerate(sections) if s[2] & 2]
    require(len(allocated) == 1 and allocated[0][1][1] == 1, "Expected one serialized allocated section")
    section_id, s = allocated[0]
    body, base = data[s[4]:s[4] + s[5]], s[3]
    symbols, relocs = {}, []
    for t in sections:
        if t[1] == 2:
            st = sections[t[6]]
            names = data[st[4]:st[4] + st[5]]
            for p in range(t[4], t[4] + t[5], t[9]):
                name, value, _, _, _, index = struct.unpack_from("<IIIBBH", data, p)
                if name and index:
                    symbols[names[name:].split(b"\0", 1)[0].decode()] = value
        if t[1] == 9 and t[7] == section_id:
            for p in range(t[4], t[4] + t[5], t[9]):
                address, info = struct.unpack_from("<II", data, p)
                require((info & 255) in (2, 28, 29, 40), "Unknown ARM relocation")
                if (info & 255) == 2:
                    off = address - base
                    require(0 <= off <= len(body) - 4, "Bad ABS32 offset")
                    require(base <= u32(body, off) < base + len(body), "Non-internal ABS32")
                    relocs.append(off)
    return base, body, symbols, sorted(set(relocs))
