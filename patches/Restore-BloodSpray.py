"""Restore the Wrong End 1 spray. Run with the game closed:
py patches/Restore-BloodSpray.py CorpseParty_Data
Apply after the other Chapter 1 audio patches. Restore both files from
blood-spray-original to undo this patch.
"""
import numpy as np
import gc
import hashlib
import io
from pathlib import Path
import shutil
import struct
import sys
import uuid
import wave

import UnityPy


def bank(pcm):
    # FSB5 v1, one PCM16 sample, no names. Frequency index 9, stereo.
    header = struct.pack("<4s7I", b"FSB5", 1, 1, 8, 0, len(pcm), 2, 1)
    header += bytes(4) + hashlib.sha256(pcm).digest()[:16] + bytes(8)
    return header + struct.pack("<Q", (len(pcm) // 4 << 34) | (9 << 1) | 32) + pcm


def decode(clip):
    with wave.open(io.BytesIO(next(iter(clip.samples.values())))) as wav:
        if (wav.getnchannels(), wav.getsampwidth(), wav.getframerate()) != (2, 2, 48000):
            raise ValueError("Expected stereo 48 kHz PCM16")
        return np.frombuffer(wav.readframes(wav.getnframes()), "<i2").reshape(-1, 2)


def build_mix(data):
    voices = UnityPy.load(str(data / "resources.assets"))
    effects = UnityPy.load(str(data / "StreamingAssets/PC/SE/sedata"))
    voice = decode(next(o.read() for o in voices.objects if o.path_id == 11766))
    spray = decode(next(o.read() for o in effects.objects if o.type.name == "AudioClip"
                        and o.peek_name().lower() == "cop-se_k116_chisibuki"))
    # PSP timing corrected for capture drift. Keep SE145 and the SE126 heartbeat scripted.
    delay = 20758
    mix = np.zeros((delay + len(spray), 2))
    mix[:len(voice)] = voice
    mix[delay:] += .36 * spray
    if np.max(np.abs(mix)) >= 32768:
        raise ValueError("Mix would clip")
    return np.rint(mix).astype("<i2").tobytes()


def install(data):
    assets = data / "resources.assets"
    resource = data / "resources.resource"
    metadata = assets.read_bytes()
    start = 39288600
    if len(metadata) != 52737016 or metadata[start+4:start+12] != b"NAO_0383":
        raise ValueError("Unsupported game build")
    if struct.unpack_from("<QQI", metadata, start+68) != (1114575456, 33760, 1):
        raise ValueError("Unexpected or already patched NAO_0383")
    pcm = build_mix(data)
    if hashlib.sha256(pcm).hexdigest() != "bd8fc78ad80c007028a361fe80652aaa3ab5e021938878d4ee08bf9be1613983":
        raise ValueError("Mix differs from preview 19")

    # Preserve every existing stream. Redirect only path ID 11766 to the new bank.
    offset = (resource.stat().st_size + 31) & ~31
    audio = bank(pcm)
    raw = bytearray(metadata)
    struct.pack_into("<f", raw, start+28, len(pcm) / (4 * 48000))
    struct.pack_into("<I", raw, start+12, 0)  # Decompress on load
    struct.pack_into("<QQI", raw, start+68, offset, len(audio), 0)  # PCM

    backup = data.parent / "blood-spray-original"
    # Inherit the game directory's permissions on Windows. Private temp
    # directories otherwise leave the installed assets readable only by the installer.
    staged = data / (".blood-spray-" + uuid.uuid4().hex)
    staged.mkdir()
    try:
        new_assets = staged / assets.name
        new_resource = staged / resource.name
        new_assets.write_bytes(raw)
        shutil.copyfile(resource, new_resource)
        with new_resource.open("ab") as output:
            output.write(bytes(offset - output.tell()))
            output.write(audio)
        verify(new_assets, pcm)
        gc.collect()  # Release UnityPy file handles before replacing files on Windows.
        backup.mkdir()
        shutil.copyfile(assets, backup / assets.name)
        shutil.copyfile(resource, backup / resource.name)
        # Until the metadata switch the appended bank is unused.
        new_resource.replace(resource)
        try:
            new_assets.replace(assets)
        except OSError:
            shutil.copyfile(backup / resource.name, resource)
            raise
    finally:
        shutil.rmtree(staged)
    print("Installed NAO_0383. Original files saved in", backup)


def verify(path, pcm):
    env = UnityPy.load(str(path))
    clip = next(o.read() for o in env.objects if o.path_id == 11766)
    with wave.open(io.BytesIO(next(iter(clip.samples.values())))) as wav:
        if (wav.getnchannels(), wav.getframerate(), wav.getnframes()) != (2, 48000, 199287):
            raise ValueError("Wrong clip format")
        if wav.readframes(wav.getnframes()) != pcm:
            raise ValueError("Decoded mix does not match the timed preview")


if __name__ == "__main__":
    install(Path(sys.argv[1]).resolve())
