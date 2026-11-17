"""Stage 2: recover ABS32 relocations from two final links; generate constants."""
import argparse
import struct
from pathlib import Path
from common import LINK, DELTA, FLASH, elf, require, json_write, output_dir

def generate(first, second, out):
    base, body, symbols, _ = elf(Path(first).read_bytes())
    high, other, _, _ = elf(Path(second).read_bytes())
    require(base == LINK and high == LINK + DELTA and len(body) == len(other), "Dual-link layout changed")
    relocs = []
    whole = len(body) // 4 * 4
    for off in range(0, whole, 4):
        a, b = struct.unpack_from("<I", body, off)[0], struct.unpack_from("<I", other, off)[0]
        if a != b:
            require(b - a == DELTA and LINK <= a < LINK + len(body),
                    "Non-ABS32 dual-link change at " + hex(off))
            relocs.append(off)
    require(body[whole:] == other[whole:] and relocs, "Unexpected tail or empty relocation table")
    body += bytes(-len(body) % 4)
    reloc_offset = len(body)
    payload = body + b"".join(struct.pack("<I", off) for off in relocs)
    payload += bytes(-len(payload) % 256)
    require(len(payload) <= 0x4000, "Payload exceeds reserved SPI area")
    constants = dict(PAYLOAD_BYTES=len(payload), PAYLOAD_FLASH=FLASH,
                     PAYLOAD_SUM=sum(payload) & 0xffffffff, RELOC_COUNT=len(relocs),
                     RELOC_OFFSET=reloc_offset, PAYLOAD_LINK=LINK,
                     ENTRY_OFFSET=symbols["permanent_entry"] - LINK)
    (out / "payload.bin").write_bytes(payload)
    json_write(out / "constants.json", constants)
    json_write(out / "relocations.json", relocs)
    # Informational header; the historical loader used the equivalent -D flags.
    (out / "constants.h").write_text(
        "".join("#define %s %du\n" % pair for pair in constants.items()), encoding="ascii")
    return constants, symbols, relocs

if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("first", type=Path)
    ap.add_argument("second", type=Path)
    ap.add_argument("--out", type=Path, default=Path("build/arm"))
    a = ap.parse_args()
    generate(a.first, a.second, output_dir(a.out))
