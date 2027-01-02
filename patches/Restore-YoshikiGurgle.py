"""Restore the two wet sounds and drips on YOS_0114 after Restore-BloodPour.py."""
import gc
import hashlib
import io
from pathlib import Path
import struct
import sys
import uuid
import wave

import numpy as np
import UnityPy


def voice(path):
    env = UnityPy.load(str(path))
    obj = next(o for o in env.objects if o.path_id == 4185)
    clip = obj.read()
    if clip.m_Name != "YOS_0114" or clip.m_Resource.m_Source != "resources.resource":
        raise ValueError("Unexpected Chapter 2 voice resource")
    with wave.open(io.BytesIO(next(iter(clip.samples.values())))) as wav:
        if wav.getframerate() != 48000 or wav.getsampwidth() != 2 or wav.getnchannels() != 2:
            raise ValueError("Unexpected voice format")
        return obj.byte_start, wav.readframes(wav.getnframes())


def install(data):
    assets = data / "resources.assets"
    stream = data / "resources.resource"
    pos, original = voice(assets)
    gc.collect()
    if hashlib.sha256(original).hexdigest() != "453f26c78905383e77fe7740263feb97d2f93fa54aac54d8074c303110990599":
        raise ValueError("Already patched or unexpected YOS_0114")
    # The original is dual mono. Keep both channels and extend for the final drip.
    mix = np.fromfile(Path(__file__).with_name("YoshikiWetEffects.pcm"), dtype="<i2").astype(np.int32)
    samples = np.frombuffer(original, "<i2")[::2]
    mix[:len(samples)] += samples
    mono = mix.astype("<i2")
    if hashlib.sha256(mono.tobytes()).hexdigest() != "113ea38f38146181a5e4e80094228ce8b003f97327767bdfdc144836855a328f":
        raise ValueError("Mix differs from approved preview")
    pcm = mono.repeat(2).tobytes()
    bank = struct.pack("<4s7I", b"FSB5", 1, 1, 8, 0, len(pcm), 2, 1)
    bank += bytes(4) + hashlib.sha256(pcm).digest()[:16] + bytes(8)
    bank += struct.pack("<Q", (len(mono) << 34) | 50) + pcm
    size = stream.stat().st_size
    offset = (size + 31) & ~31
    raw = bytearray(assets.read_bytes())
    if raw[pos+4:pos+12] != b"YOS_0114" or struct.unpack_from("<QQI", raw, pos+68) != (158840096, 101536, 1):
        raise ValueError("Unexpected voice metadata")
    struct.pack_into("<I", raw, pos+12, 0)
    struct.pack_into("<f", raw, pos+28, len(mono)/48000)
    struct.pack_into("<QQI", raw, pos+68, offset, len(bank), 0)
    backup = data.parent / "wrong-end-2-gurgle-original"
    backup.mkdir()
    (backup / assets.name).write_bytes(assets.read_bytes())
    (backup / "stream-size.txt").write_text(str(size))
    staged = data / (uuid.uuid4().hex + ".assets")
    try:
        staged.write_bytes(raw)
        with stream.open("r+b") as out:
            if out.seek(0, 2) != size:
                raise RuntimeError("Audio resource changed during staging")
            out.write(bytes(offset-size) + bank)
        if voice(staged)[1] != pcm:
            raise ValueError("Decoded audio verification failed")
        gc.collect()
        staged.replace(assets)
    except Exception:
        gc.collect()
        if stream.stat().st_size == offset + len(bank):
            with stream.open("r+b") as out:
                out.truncate(size)
        raise
    finally:
        staged.unlink(missing_ok=True)


if __name__ == "__main__":
    install(Path(sys.argv[1]).resolve())
