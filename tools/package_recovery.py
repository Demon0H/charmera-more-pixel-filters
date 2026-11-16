"""Package two matching post-bridge readbacks as an SD recovery file; no device I/O."""
import argparse
import hashlib
import json
from pathlib import Path

EXPECTED = 'af780ac2dc4ca3a146d6bbdb5670c5f2584f41aa20535d16ad1762cdde1703e9'
ROOT = Path(__file__).resolve().parents[1]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('readback1', type=Path)
    parser.add_argument('readback2', type=Path)
    args = parser.parse_args()
    full = args.readback1.read_bytes()
    assert full == args.readback2.read_bytes()
    assert len(full) == 0x200000 and hashlib.sha256(full).hexdigest() == EXPECTED
    assert full[:4] == b'SPII' and full[0x2aba0:0x2aba4] == bytes.fromhex('010051e3')
    assert all(value == 255 for value in full[0x1e0000:])
    raw = full[:0x1e0000]
    stamp = raw[0x218c4:0x218d0].decode('ascii')
    assert len(stamp) == 12 and stamp.isdecimal()
    name = f'JH_5408{stamp}_{sum(raw) & 0xffffffff:08X}.bin'
    digest = hashlib.sha256(raw).hexdigest()
    out = ROOT / 'firmware/recovery'
    out.mkdir(parents=True, exist_ok=True)
    (out / name).write_bytes(raw)
    (out / 'SHA256SUMS').write_text(f'{digest}  {name}\n', encoding='ascii')
    metadata = dict(filename=name, bytes=len(raw), file_sha256=digest,
                    full_flash_sha256=EXPECTED, source='two matching physical post-bridge Flash readbacks',
                    two_reads_identical=True, debug_bridge=True, added_pixel_filters=False,
                    unmodified_factory_firmware=False, updater_must_still_boot=True)
    (out / 'manifest.json').write_text(json.dumps(metadata, indent=2) + '\n', encoding='utf-8')
    bridge_dir = ROOT / 'firmware/bridge'
    bridge_dir.mkdir(parents=True, exist_ok=True)
    bridge_name = 'JH_5408202611020010_0F065D54.bin'
    assert raw[0x218c4:0x218d0] == b'202505201029' and sum(raw) & 0xffffffff == 0x0f065d54
    (bridge_dir / bridge_name).write_bytes(raw)
    (bridge_dir / 'SHA256SUMS').write_text(f'{digest}  {bridge_name}\n', encoding='ascii')
    bridge = dict(metadata, filename=bridge_name, role='initial USB debug bridge',
                  filename_timestamp='202611020010', embedded_timestamp=stamp,
                  timestamp_mismatch_intentional=True, remove_after_verified_bridge_backup=True)
    (bridge_dir / 'manifest.json').write_text(json.dumps(bridge, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(metadata, indent=2))


if __name__ == '__main__':
    main()
