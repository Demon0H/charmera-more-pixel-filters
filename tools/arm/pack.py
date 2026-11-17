"""Stage 4: inject the loader/payload, timestamp and filename checksum. Offline."""
import argparse
import json
import re
import struct
from pathlib import Path
from common import (BASE_PATH, BASE_RAW_SHA, WORKER, WORKER_END, FLASH, HOOK,
                    LINK, STAMP_OFFSET, RELEASE_STAMP, SD_SIZE, base_image,
                    elf, require, sha, u32, arm_branch, json_write, output_dir)

def pack(base_path, payload_path, loader_path, constants, out, stamp=RELEASE_STAMP):
    raw = base_image(base_path)
    payload = Path(payload_path).read_bytes()
    address, loader, symbols, relocs = elf(Path(loader_path).read_bytes())
    require(address == WORKER and len(loader) <= WORKER_END - WORKER and not relocs, "Invalid boot loader")
    require(re.fullmatch(r"\d{12}", stamp) is not None, "Timestamp must be YYYYMMDDhhmm")
    require(constants["PAYLOAD_BYTES"] == len(payload) and len(payload) % 256 == 0, "Payload size mismatch")
    require(constants["PAYLOAD_FLASH"] == FLASH and constants["PAYLOAD_LINK"] == LINK, "Payload profile mismatch")
    require(constants["PAYLOAD_SUM"] == (sum(payload) & 0xffffffff), "Payload checksum mismatch")
    end = constants["RELOC_OFFSET"] + 4 * constants["RELOC_COUNT"]
    require(0 < constants["RELOC_OFFSET"] <= end <= len(payload) <= 0x4000, "Relocation table out of bounds")
    require(0 <= constants["ENTRY_OFFSET"] < constants["RELOC_OFFSET"], "Invalid payload entry")
    offsets = [u32(payload, i) for i in range(constants["RELOC_OFFSET"], end, 4)]
    require(offsets == sorted(set(offsets)), "Relocations must be unique and sorted")
    for off in offsets:
        require(off % 4 == 0 and 0 <= off <= constants["RELOC_OFFSET"] - 4, "Invalid relocation offset")
        require(LINK <= u32(payload, off) < LINK + constants["RELOC_OFFSET"], "Invalid relocation pointer")
    require(not any(raw[FLASH:FLASH + len(payload)]), "SPI payload space is not empty")
    require(u32(raw, HOOK + 0x200) == 0xe92d4ff0, "Original photo hook mismatch")
    require(raw[STAMP_OFFSET:STAMP_OFFSET + 12] == b"202505201029", "Original timestamp mismatch")
    result = bytearray(raw)
    result[FLASH:FLASH + len(payload)] = payload
    result[WORKER + 0x200:WORKER_END + 0x200] = loader + bytes(WORKER_END - WORKER - len(loader))
    result[HOOK + 0x200:HOOK + 0x204] = arm_branch(HOOK, symbols["boot_hook"])
    result[STAMP_OFFSET:STAMP_OFFSET + 12] = stamp.encode("ascii")
    image = bytes(result[:SD_SIZE])
    name = "JH_5408%s_%08X.bin" % (stamp, sum(image) & 0xffffffff)
    (out / name).write_bytes(image)
    (out / "permanent.raw.bin").write_bytes(result)
    (out / "loader.bin").write_bytes(loader)
    report = dict(filename=name, sha256=sha(image), raw_sha256=sha(result),
                  base_sha256=BASE_RAW_SHA, bytes=len(image), loader_bytes=len(loader),
                  payload_bytes=len(payload), payload_link=LINK, flash_payload_offset=FLASH,
                  loader_runtime=WORKER, photo_hook_runtime=HOOK, constants=constants,
                  loader_symbols=symbols, embedded_timestamp=stamp, flash_writes=False, sd_writes=False)
    return report

if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--base", type=Path, default=BASE_PATH)
    ap.add_argument("--out", type=Path, default=Path("build/arm"))
    ap.add_argument("--stamp", default=RELEASE_STAMP)
    a = ap.parse_args()
    out = output_dir(a.out)
    m = pack(a.base, out / "payload.bin", out / "loader.elf",
             json.loads((out / "constants.json").read_text()), out, a.stamp)
    json_write(out / "pack-report.json", m)
    print(json.dumps(m, indent=2))
