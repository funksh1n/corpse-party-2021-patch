"""Close the game, then run py Restore-Chapter4MenuLoop.py CorpseParty_Data.
Requires UnityPy 1.25.4, NumPy and FFmpeg with the rubberband filter.
To undo, copy menu-loop-original/bgmdata back to StreamingAssets/PC/BGM.
"""
import gc
import hashlib
import io
from pathlib import Path
import struct
import subprocess
import sys
import uuid
import wave

import numpy as np
import UnityPy
from UnityPy.streams import EndianBinaryReader

STOCK = "cf795e4c47cfda49e1ee7de801d70ca66df19d01634f8ce220b1a077582dbe45"
APPROVED = "10e1e462a4af4d26fb3d5669ccac9874c444da208c5dbe34afecbb43feba3822"
FRAMES = 970105


def digest(data):
    return hashlib.sha256(data).hexdigest()


def pcm(clip):
    with wave.open(io.BytesIO(next(iter(clip.samples.values())))) as wav:
        if wav.getparams()[:3] != (2, 2, 48000):
            raise ValueError("Unexpected OP05 audio format")
        return wav.readframes(wav.getnframes())


def retime(source):
    # Preserve the final percussion attack. Only stretch the last 48 ms.
    x = np.frombuffer(source, "<i2").reshape(-1, 2).astype(float)
    start = len(x) - 2304
    tail = x[start:].astype("float32") / 32768
    tempo = len(tail) / (FRAMES - start)
    result = subprocess.run([
        "ffmpeg", "-v", "error", "-f", "f32le", "-ar", "48000", "-ac", "2",
        "-i", "pipe:0", "-af", f"rubberband=tempo={tempo}:channels=together:window=short",
        "-f", "f32le", "pipe:1"
    ], input=np.pad(tail, ((0, 12000), (0, 0))).tobytes(), stdout=subprocess.PIPE, check=True)
    u = np.frombuffer(result.stdout, "<f4").reshape(-1, 2)[:FRAMES-start].astype(float) * 32768
    fade = np.linspace(0, 1, 720)[:, None]
    u[:720] = x[start:start+720] * (1-fade) + fade * u[:720]
    u[-144:] += np.linspace(0, 1, 144)[:, None] ** 2 * (x[0] - u[-1])
    audio = source[:start*4] + np.rint(u).astype("<i2").tobytes()
    if digest(audio) != APPROVED:
        raise ValueError("Output differs from approved preview. Check FFmpeg and Rubber Band versions.")
    return audio


def bank(audio):
    header = struct.pack("<4s7I", b"FSB5", 1, 1, 8, 0, len(audio), 2, 1)
    header += bytes(4) + hashlib.sha256(audio).digest()[:16] + bytes(8)
    return header + struct.pack("<Q", (FRAMES << 34) | (9 << 1) | 32) + audio


def load(path):
    env = UnityPy.load(str(path))
    bundle, = env.files.values()
    obj, = (o for o in env.objects if o.type.name == "AudioClip" and o.peek_name() == "CORP-PC-OP05")
    name = obj.assets_file.name
    return bundle, obj, name, obj.assets_file.reader.bytes, bundle.files[name + ".resource"].bytes


def stage(path, tmp):
    bundle, obj, name, meta, stream = load(path)
    audio = bank(retime(pcm(obj.read())))
    raw = obj.get_raw_data()
    if meta.count(raw) != 1 or len(raw) != 164:
        raise ValueError("Unexpected audio metadata")
    edited = bytearray(raw)
    struct.pack_into("<i", edited, 16, 0)  # PCM, decompress on load
    struct.pack_into("<f", edited, 32, FRAMES / 48000)
    offset = (len(stream) + 31) & ~31
    struct.pack_into("<QQI", edited, len(raw)-20, offset, len(audio), 0)
    meta = meta.replace(raw, edited)
    stream = stream.ljust(offset, b"\0") + audio
    for key, data in [(name, meta), (name + ".resource", stream)]:
        reader = EndianBinaryReader(data)
        reader.flags = bundle.files[key].flags
        bundle.files[key] = reader
    tmp.write_bytes(bundle.save(packer="lz4"))
    return digest(meta), digest(stream)


def install(data):
    path = data / "StreamingAssets/PC/BGM/bgmdata"
    backup = data.parent / "menu-loop-original/bgmdata"
    original = path.read_bytes()
    if digest(original) != STOCK:
        raise ValueError("Unexpected or already patched BGM bundle")
    tmp = path.with_name("bgmdata-" + uuid.uuid4().hex)
    try:
        expected = stage(path, tmp)
        gc.collect()
        bundle, obj, name, meta, stream = load(tmp)
        if (digest(meta), digest(stream)) != expected or digest(pcm(obj.read())) != APPROVED:
            raise ValueError("Staged bundle failed verification")
        del bundle, obj, meta, stream
        gc.collect()
        backup.parent.mkdir(exist_ok=True)
        if not backup.exists():
            with backup.open("xb") as output:
                output.write(original)
        if digest(backup.read_bytes()) != STOCK or digest(path.read_bytes()) != STOCK:
            raise ValueError("Backup or installed bundle changed")
        target = digest(tmp.read_bytes())
        tmp.replace(path)
        if digest(path.read_bytes()) != target:
            raise ValueError("Installed bundle verification failed")
        print("Verified OP05 and bundle contents. Original saved at", backup)
    finally:
        tmp.unlink(missing_ok=True)


if __name__ == "__main__":
    install(Path(sys.argv[1]).resolve())
