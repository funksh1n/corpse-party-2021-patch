"""Use SE332 instead of the quiet SE331 loop during the bathroom vision."""
from pathlib import Path
import struct
import sys
import uuid


def patch(raw):
    result = bytearray(raw)
    header = struct.pack("<I", 20) + b"chap2_scriptlist_BIN"
    counts = {65952: 0, 65984: 0}
    pos = 0
    while (pos := raw.find(header, pos)) >= 0:
        pos += len(header)
        size, = struct.unpack_from("<I", raw, pos)
        pos += 4
        if size not in counts:
            raise ValueError("Unexpected Chapter 2 script size")
        counts[size] += 1
        voice = pos + 3316 * 8
        if raw[voice:voice+8] != bytes.fromhex("12b20b0000000000"):
            raise ValueError("Unexpected Naomi cue")
        # Match both start and stop. Leave the door and all waits untouched.
        for block, command in ((3304, "0e4b010101000000"), (3318, "0e4b010000000000")):
            at = pos + block * 8
            if raw[at:at+8] != bytes.fromhex(command):
                raise ValueError("Unexpected or already patched bathroom loop")
            result[at+1] = 0x4c
    if counts != {65952: 3, 65984: 1}:
        raise ValueError("Expected four Chapter 2 scripts")
    return bytes(result)


if __name__ == "__main__":
    path = Path(sys.argv[1]).resolve() / "resources.assets"
    original = path.read_bytes()
    fixed = patch(original)
    backup = path.parent.parent / "bathroom-ambience-original"
    backup.mkdir()
    (backup / path.name).write_bytes(original)
    staged = path.parent / uuid.uuid4().hex
    try:
        staged.write_bytes(fixed)
        if staged.read_bytes() != fixed or path.read_bytes() != original:
            raise RuntimeError("Assets changed during installation")
        staged.replace(path)
    finally:
        staged.unlink(missing_ok=True)
