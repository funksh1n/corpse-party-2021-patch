"""Correct the two English Chapter 2 basement door messages."""
from pathlib import Path
import gc
import shutil
import struct
import sys
import uuid
import UnityPy


def string(text):
    value = text.encode("utf-8")
    return struct.pack("<I", len(value)) + value + bytes(-len(value) % 4)


def load(path):
    return next(iter(UnityPy.load(str(path)).files.values()))


def install(data):
    path = data / "resources.assets"
    source = load(path)
    target = next(o for o in source.objects.values() if o.type.name == "MonoBehaviour"
                  and o.get_raw_data()[32:60] == b"CpEventMessageData_chap2_en2")
    raw = target.get_raw_data()
    for old, new in (
        ("[basement]", "[Basement]"),
        (" [Takamine Yanagibori, ", " [Takamine Yanagihori, "),
        ("Principal of Tenjin Elementary School]. ", "Principal of Heavenly Host Elementary School]. "),
    ):
        if raw.count(string(old)) != 1:
            raise ValueError("Already patched or unexpected door text: " + old)
        raw = raw.replace(string(old), string(new))
    target.set_raw_data(raw)
    backup = data.parent / "basement-door-original"
    folder = data / uuid.uuid4().hex
    folder.mkdir()
    try:
        staged = Path(folder) / path.name
        staged.write_bytes(source.save())
        check = load(staged)
        if source.objects.keys() != check.objects.keys() or any(
            check.objects[i].get_raw_data() != (raw if i == target.path_id else obj.get_raw_data())
            for i, obj in source.objects.items()
        ):
            raise ValueError("Unexpected change in staged resources")
        del source, target, check
        gc.collect()
        backup.mkdir()
        shutil.copyfile(path, backup / path.name)
        staged.replace(path)
    finally:
        shutil.rmtree(folder)
    print("Verified and installed English basement door corrections.")


if __name__ == "__main__":
    install(Path(sys.argv[1]).resolve())

