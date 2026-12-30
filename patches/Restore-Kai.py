"""Install Kai's 3DS line through the stock voice resource lookup."""
import copy
import gc
import hashlib
import io
from pathlib import Path
import shutil
import struct
import sys
import wave
import UnityPy


def load(path):
    return next(iter(UnityPy.load(str(path)).files.values()))


def install(data):
    wav = Path(__file__).with_name("Kai_dry.wav").read_bytes()
    if hashlib.sha256(wav).hexdigest() != "6671fdbd16a73b91f4aa12b323c339ef2aba98606037e43f17b78197eb73b849":
        raise ValueError("Expected approved Kai extraction")
    with wave.open(io.BytesIO(wav)) as source:
        pcm = source.readframes(source.getnframes())
    # One 48 kHz mono PCM16 FSB5 sample.
    bank = struct.pack("<4s7I", b"FSB5", 1, 1, 8, 0, len(pcm), 2, 1)
    bank += bytes(4) + hashlib.sha256(pcm).digest()[:16] + bytes(8)
    bank += struct.pack("<Q", (len(pcm) // 2 << 34) | 18) + pcm
    assets, managers, stream = "resources.assets", "globalgamemanagers", "resources.resource"
    files = (assets, managers)
    f, g = [load(data / n) for n in files]
    manager = next(o for o in g.objects.values() if o.type.name == "ResourceManager")
    table = manager.read()
    entries = table.m_Container
    key = "sound/voice/okw_0000"
    index = next(i for i, item in enumerate(entries) if item[0] == "sound/voice/okw_0001")
    ref = copy.copy(entries[index][1])
    if any(k.endswith("/okw_0000") for k, _ in entries) or g.externals[ref.m_FileID-1].path != assets:
        raise ValueError("Already installed or incompatible voice lookup")
    obj = copy.copy(f.objects[ref.m_PathID])
    obj.path_id = max(f.objects) + 1
    clip = obj.read()
    if clip.m_Name != "OKW_0001" or clip.m_Resource.m_Source != stream:
        raise ValueError("Unexpected voice template")
    size = (data / stream).stat().st_size
    offset = (size + 31) & ~31
    clip.m_Name = "OKW_0000"
    clip.m_LoadType = clip.m_CompressionFormat = 0
    clip.m_Channels = 1
    clip.m_Length = len(pcm) / 96000
    clip.m_Resource.m_Offset, clip.m_Resource.m_Size = offset, len(bank)
    clip.save()
    f.objects[obj.path_id] = obj
    ref.m_PathID = obj.path_id
    entries.insert(index, (key, ref))
    table.save()
    backup = data.parent / "kai-voice-original"
    backup.mkdir()
    staged = backup / "staged"
    staged.mkdir()
    for name, original in zip(files, (f, g)):
        shutil.copyfile(data / name, backup / name)
        (staged / name).write_bytes(original.save())
        check = load(staged / name)
        if original.objects.keys() != check.objects.keys() or any(
                o.get_raw_data() != check.objects[i].get_raw_data()
                for i, o in original.objects.items() if o not in (manager, obj)):
            raise ValueError("Unexpected object change in " + name)
    (backup / "stream-size.txt").write_text(str(size))
    del original, check, f, g, manager, table, entries, ref, clip, obj
    gc.collect()
    try:
        with (data / stream).open("ab") as out:
            out.write(bytes(offset-size) + bank)
        for n in files:
            (staged / n).replace(data / n)
        verify(data, pcm)
    except Exception:
        gc.collect()
        for n in files:
            shutil.copyfile(backup / n, data / n)
        with (data / stream).open("r+b") as out:
            out.truncate(size)
        raise
    staged.rmdir()
    print("Verified OKW_0000 and decoded PCM. Backup:", backup)


def verify(data, pcm):
    g = load(data / "globalgamemanagers")
    table = next(o.read() for o in g.objects.values() if o.type.name == "ResourceManager")
    ref = dict(table.m_Container)["sound/voice/okw_0000"]
    clip = load(data / g.externals[ref.m_FileID-1].path).objects[ref.m_PathID].read()
    with wave.open(io.BytesIO(next(iter(clip.samples.values())))) as result:
        if (clip.m_Name, result.getnchannels(), result.getframerate(), result.readframes(result.getnframes())) != (
                "OKW_0000", 1, 48000, pcm):
            raise ValueError("Voice verification failed")


if __name__ == "__main__":
    install(Path(sys.argv[1]).resolve())
