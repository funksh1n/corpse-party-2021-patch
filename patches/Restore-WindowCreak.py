"""Rebuild the unshifted window mix from the installed game's voice and SE040."""
import gc
import hashlib
import io
from pathlib import Path
import sys
import struct
import shutil
import uuid
import wave
import zlib

import numpy as np
import UnityPy


def mono(bundle, name, path_id=None):
    env = UnityPy.load(str(bundle))
    clip, = (o.read() for o in env.objects if o.type.name == "AudioClip"
             and (path_id is None or o.path_id == path_id)
             and o.peek_name().lower() == name.lower())
    with wave.open(io.BytesIO(next(iter(clip.samples.values())))) as wav:
        if wav.getframerate() != 48000 or wav.getsampwidth() != 2:
            raise ValueError("Unexpected audio format")
        samples = np.frombuffer(wav.readframes(wav.getnframes()), "<i2")
        return samples.reshape(-1, wav.getnchannels()).mean(1) / 32768


def base_mix(data):
    voice = mono(data / "resources.assets", "SEI_0025", 10627)
    creak = mono(data / "StreamingAssets/PC/SE/sedata", "COP-SE_k014_rope_kisimi_Long_02")
    t = np.arange(len(voice)) / 48000

    def fade(start, end):
        return .5 - .5 * np.cos(np.pi * np.clip((t - start) / (end - start), 0, 1))

    # End the pull at the release, then reduce gain as the louder grunt starts.
    mix = voice * (1.83 - 1.44 * fade(2.784, 2.796))
    mix += .48 * (creak[:len(t)] * (1 - fade(2.717, 2.735)))
    pcm = np.rint(mix * (.87 / np.max(abs(mix))) * 32767)
    return np.rint(pcm * (32767 / 32768)).astype(np.int32)[:, None]


def bank(pcm):
    # FSB5 v1, one PCM16 sample, no names. Frequency index 9, stereo.
    header = struct.pack("<4s7I", b"FSB5", 1, 1, 8, 0, len(pcm), 2, 1)
    header += bytes(4) + hashlib.sha256(pcm).digest()[:16] + bytes(8)
    return header + struct.pack("<Q", (len(pcm) // 4 << 34) | (9 << 1) | 32) + pcm


def install(data):
    assets = data / "resources.assets"
    resource = data / "resources.resource"
    metadata = assets.read_bytes()
    if hashlib.sha256(metadata).hexdigest() != "ed4f51019e8f27d20330aea2b99d2abd97d5a77e2222cb7226fbc75589044819":
        raise ValueError("Already patched or unsupported resources.assets")
    if resource.stat().st_size != 1456676554:
        raise ValueError("Unexpected resources.resource size")

    base = base_mix(data)
    delta = Path(__file__).with_name("WindowRelease.zlib").read_bytes()
    release = np.frombuffer(zlib.decompress(delta), "<i4").reshape(-1, 2)
    pcm = (base + release).astype("<i2").tobytes()
    if hashlib.sha256(pcm).hexdigest() != "0c40a31c3696d93f67875286aa8bb45f77b107336096ca702182dc053c778e1e":
        raise ValueError("Unexpected game assets or decoder output")

    # Preserve every existing stream. Redirect only path ID 10627 to the new bank.
    offset = (resource.stat().st_size + 31) & ~31
    audio = bank(pcm)
    raw = bytearray(metadata)
    start = 39187016
    if raw[start+4:start+12] != b"SEI_0025" or struct.unpack_from("<QQI", raw, start+68) != (975087840, 169312, 1):
        raise ValueError("Unexpected SEI_0025 metadata")
    struct.pack_into("<I", raw, start+12, 0)  # Decompress on load
    struct.pack_into("<QQI", raw, start+68, offset, len(audio), 0)  # PCM

    backup = data.parent / "window-creak-original"
    # Inherit the game directory's permissions on Windows. Private temp
    # directories otherwise leave the installed assets readable only by the installer.
    staged = data / (".window-creak-" + uuid.uuid4().hex)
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
    print("Installed SEI_0025. Original files saved in", backup)


def verify(path, pcm):
    env = UnityPy.load(str(path))
    clip = next(o.read() for o in env.objects if o.path_id == 10627)
    with wave.open(io.BytesIO(next(iter(clip.samples.values())))) as wav:
        if (wav.getnchannels(), wav.getframerate(), wav.getnframes()) != (2, 48000, 201216):
            raise ValueError("Wrong clip format")
        if wav.readframes(wav.getnframes()) != pcm:
            raise ValueError("Decoded mix does not match the unshifted preview")


if __name__ == "__main__":
    install(Path(sys.argv[1]).resolve())
