"""Restore both PSP scissors contacts on NAO_0377. Run with CorpseParty_Data after Restore-Scissors.py."""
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


def install(data):
    assets = data / "resources.assets"
    resource = data / "resources.resource"
    metadata = assets.read_bytes()
    start = 39188992
    if len(metadata) != 52737016 or metadata[start+4:start+12] != b"NAO_0377":
        raise ValueError("Unsupported game build")
    if struct.unpack_from("<QQI", metadata, start+68) != (978064704, 103232, 1):
        raise ValueError("Unexpected or already patched NAO_0377")
    env = UnityPy.load(str(assets))
    clip = next(o.read() for o in env.objects if o.path_id == 10649)
    with wave.open(io.BytesIO(next(iter(clip.samples.values())))) as wav:
        voice = np.frombuffer(wav.readframes(wav.getnframes()), "<i2")
    del env, clip
    with wave.open(str(Path(__file__).with_name("ScissorsContacts.wav"))) as wav:
        scrape = np.frombuffer(wav.readframes(wav.getnframes()), "<i2")
    # The layer includes the +6 dB boost on the first pair only.
    mixed = voice.astype(np.int32) + scrape
    if mixed.min() < -32768 or mixed.max() > 32767:
        raise ValueError("Mix would clip")
    pcm = mixed.astype("<i2").tobytes()
    if hashlib.sha256(pcm).hexdigest() != "5d6e96131ddf3cb565862337609ecf3f5559e2413eb4cb7cd0080ca808ac596d":
        raise ValueError("Mix differs from preview 14")

    # Preserve every existing stream. Redirect only path ID 10649 to the new bank.
    offset = (resource.stat().st_size + 31) & ~31
    audio = bank(pcm)
    raw = bytearray(metadata)
    struct.pack_into("<I", raw, start+12, 0)  # Decompress on load
    struct.pack_into("<QQI", raw, start+68, offset, len(audio), 0)  # PCM

    backup = data.parent / "more-scissors-original"
    # Inherit the game directory's permissions on Windows. Private temp
    # directories otherwise leave the installed assets readable only by the installer.
    staged = data / (".more-scissors-" + uuid.uuid4().hex)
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
    print("Installed NAO_0377. Original files saved in", backup)


def verify(path, pcm):
    env = UnityPy.load(str(path))
    clip = next(o.read() for o in env.objects if o.path_id == 10649)
    with wave.open(io.BytesIO(next(iter(clip.samples.values())))) as wav:
        if (wav.getnchannels(), wav.getframerate(), wav.getnframes()) != (2, 48000, 133377):
            raise ValueError("Wrong clip format")
        if wav.readframes(wav.getnframes()) != pcm:
            raise ValueError("Decoded mix does not match the approved extraction")


if __name__ == "__main__":
    install(Path(sys.argv[1]).resolve())
