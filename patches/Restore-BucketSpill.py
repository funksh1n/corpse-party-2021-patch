"""With the game closed, run this script with CorpseParty_Data as its argument.
Apply after the Chapter 1 voice patches. Restore resources.assets from
bucket-spill-original to undo this change before installing earlier patches.
"""
import hashlib
from pathlib import Path
import struct
import sys
import uuid

# The English script has different message numbers. Both pickup routes
# in each language use NAO_0353 for the scream.
SCRIPTS = {
    "89315151b858682ede42447ded0e91514dbddd8583f314b32af1cfe89a2cf160":
        [(8076, 1271), (8153, 1278)],
    "a7cafffd0c4d1f1f7e99093a9fb83aa815ad5c1e0f367ae737a0be76067596ef":
        [(8080, 1367), (8157, 1374)],
}
HEADER = struct.pack("<I", 20) + b"chap1_scriptlist_BIN"
SPILL = bytes.fromhex("0e3e000100000000")


def patch(original):
    result = bytearray(original)
    counts = [0, 0]
    pos = 0
    while (pos := original.find(HEADER, pos)) != -1:
        pos += len(HEADER)
        size, = struct.unpack_from("<I", original, pos)
        pos += 4
        digest = hashlib.sha256(original[pos:pos + size]).hexdigest()
        if digest not in SCRIPTS:
            raise ValueError("Unsupported or already patched Chapter 1 script")
        counts[int(size == 70200)] += 1
        for block, message in SCRIPTS[digest]:
            first = pos + block * 8
            scream = first + 12 * 8
            if (original[first:first + 8] != SPILL or
                    original[scream:scream + 8] != struct.pack("<BH5x", 10, message)):
                raise ValueError("Unexpected bucket event")
            # Move the existing one-shot immediately before the scream.
            # Keep the command count, all waits, and the later SE124 intact.
            result[first:scream] = original[first + 8:scream] + SPILL
    if counts != [3, 1]:
        raise ValueError("Expected all four Chapter 1 scripts")
    return result


def install(data):
    path = data / "resources.assets"
    original = path.read_bytes()
    patched = patch(original)
    backup = data.parent / "bucket-spill-original"
    backup.mkdir()
    with (backup / path.name).open("xb") as output:
        output.write(original)
    staged = data / (".bucket-spill-" + uuid.uuid4().hex)
    try:
        staged.write_bytes(patched)
        if staged.read_bytes() != patched or path.read_bytes() != original:
            raise RuntimeError("File changed during installation")
        staged.replace(path)
    finally:
        staged.unlink(missing_ok=True)


if __name__ == "__main__":
    install(Path(sys.argv[1]).resolve())
