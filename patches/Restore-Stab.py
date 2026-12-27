"""Add both PSP impacts to NAO_0383 after Restore-BloodSpray.py.
Close the game and run py patches/Restore-Stab.py CorpseParty_Data.
Restore the two files in stab-original to return to the spray-only mix.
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


def build_mix(data, voice_dir=None):
    voices = UnityPy.load(str((voice_dir or data) / "resources.assets"))
    base = decode(next(o.read() for o in voices.objects if o.path_id == 11766))
    if hashlib.sha256(base.tobytes()).hexdigest() != "bd8fc78ad80c007028a361fe80652aaa3ab5e021938878d4ee08bf9be1613983":
        raise ValueError("Expected the installed blood spray mix")
    # Preview 08, raw PSP residual with +3 dB on the first impact only.
    with wave.open(str(Path(__file__).with_name("StabImpacts.wav"))) as wav:
        if (wav.getnchannels(), wav.getframerate(), wav.getsampwidth()) != (2, 48000, 2):
            raise ValueError("Unexpected impact format")
        impacts = np.frombuffer(wav.readframes(wav.getnframes()), "<i2").reshape(-1, 2)
    mix = base.astype(np.int32)
    mix[:len(impacts)] += impacts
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
    if struct.unpack_from("<QQI", metadata, start+68) != (1459867040, 797216, 0):
        raise ValueError("Unexpected or already patched NAO_0383")
    pcm = build_mix(data)
    if hashlib.sha256(pcm).hexdigest() != "734c35b395fb7a3f980c61824c7ddac6fe4fbdc26cd10ec8bdf7da3a805026de":
        raise ValueError("Mix differs from raw impact preview")

    # Preserve every existing stream. Redirect only path ID 11766 to the new bank.
    offset = (resource.stat().st_size + 31) & ~31
    audio = bank(pcm)
    raw = bytearray(metadata)
    struct.pack_into("<f", raw, start+28, len(pcm) / (4 * 48000))
    struct.pack_into("<I", raw, start+12, 0)  # Decompress on load
    struct.pack_into("<QQI", raw, start+68, offset, len(audio), 0)  # PCM

    backup = data.parent / "stab-original"
    # Inherit the game directory's permissions on Windows. Private temp
    # directories otherwise leave the installed assets readable only by the installer.
    staged = data / (".stab-" + uuid.uuid4().hex)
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
