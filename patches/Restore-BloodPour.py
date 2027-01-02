"""Chapter 2 Wrong End 2. Run with the closed game's CorpseParty_Data folder."""
from pathlib import Path
import struct
import sys
import uuid

HEADER = struct.pack("<I", 20) + b"chap2_scriptlist_BIN"
QUIET = bytes.fromhex("0e5c010100000000")  # SE348, volume 0.05
POUR = bytes.fromhex("0e5d010100000000")   # SE349, same pour at 0.75
ANIMATION = bytes.fromhex(
    "2528000000000000 2110ad0001ad0100 2528000000000000 2110ad0001ae0100 "
    "250a000000000000 2110ad0001af0100 250a000000000000"
)


def patch(data):
    out = bytearray(data)
    counts = {65952: 0, 65984: 0}
    pos = 0
    while (pos := data.find(HEADER, pos)) >= 0:
        pos += len(HEADER)
        size, = struct.unpack_from("<I", data, pos)
        pos += 4
        if size not in counts:
            raise ValueError("Unknown Chapter 2 script")
        counts[size] += 1
        block, line = (4058, 700) if size == 65984 else (4059, 647)
        start = pos + 8 * block
        scene = data[start:start + 26 * 8]
        if (scene[:64] != QUIET + ANIMATION or
                scene[64:72] != struct.pack("<BH5x", 10, line) or
                scene[144:152] != struct.pack("<BH5x", 10, line + 2) or
                scene[200:] != bytes.fromhex("3302000000000000")):
            raise ValueError("Unexpected or already patched Wrong End 2 sequence")
        # Preserve the first pour at the start of the blood animation.
        for offset in (0, 17, 23):
            at = start + offset * 8
            if data[at:at + 8] != QUIET:
                raise ValueError("Unexpected later pour")
            out[at:at + 8] = POUR
    if counts != {65952: 3, 65984: 1}:
        raise ValueError("Missing Chapter 2 scripts")
    return bytes(out)


def install(data):
    path = data / "resources.assets"
    original = path.read_bytes()
    result = patch(original)
    backup = data.parent / "wrong-end-2-pour-original"
    backup.mkdir()
    (backup / path.name).write_bytes(original)
    staged = data / (".pour-" + uuid.uuid4().hex)
    try:
        staged.write_bytes(result)
        if staged.read_bytes() != result or path.read_bytes() != original:
            raise RuntimeError("Assets changed while staging")
        staged.replace(path)
    finally:
        staged.unlink(missing_ok=True)


if __name__ == "__main__":
    install(Path(sys.argv[1]).resolve())
