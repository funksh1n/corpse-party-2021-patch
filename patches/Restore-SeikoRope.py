"""Mix SE040 into Seiko's hanging dialogue. Run after the window and infirmary fixes."""
import gc
import hashlib
import io
from pathlib import Path
import shutil
import struct
import sys
import uuid
import wave

import numpy as np
import UnityPy


def samples(clip):
    with wave.open(io.BytesIO(next(iter(clip.samples.values())))) as wav:
        if (wav.getnchannels(), wav.getframerate(), wav.getsampwidth()) != (2, 48000, 2):
            raise ValueError("Expected stereo 48 kHz PCM16")
        return np.frombuffer(wav.readframes(wav.getnframes()), "<i2")


def mix(data):
    voices = UnityPy.load(str(data / "resources.assets"))
    effects = UnityPy.load(str(data / "StreamingAssets/PC/SE/sedata"))
    voice = next(o.read() for o in voices.objects if o.path_id == 3649)
    rope = next(o.read() for o in effects.objects if o.type.name == "AudioClip"
                and o.peek_name().lower() == "cop-se_k014_rope_kisimi_long_02")
    audio = samples(voice).astype(np.int32)
    creak = samples(rope)
    audio[:len(creak)] += creak
    if audio.min() < -32768 or audio.max() > 32767:
        raise ValueError("Mix would clip")
    return audio.astype("<i2").tobytes()


def bank(pcm):
    # FSB5 v1, one PCM16 sample, no names. Frequency index 9, stereo.
    header = struct.pack("<4s7I", b"FSB5", 1, 1, 8, 0, len(pcm), 2, 1)
    header += bytes(4) + hashlib.sha256(pcm).digest()[:16] + bytes(8)
    return header + struct.pack("<Q", (len(pcm) // 4 << 34) | (9 << 1) | 32) + pcm


def install(data):
    assets = data / "resources.assets"
    resource = data / "resources.resource"
    metadata = assets.read_bytes()
    # Accept the original game and builds with the previous audio patches.
    versions = {
        "9dfcb6ecd69173b34337f0291c084a98d86f4fd13ded02abef4573627aab356c": 1457605996,
        "ed4f51019e8f27d20330aea2b99d2abd97d5a77e2222cb7226fbc75589044819": 1456676554,
        "b410185f1ff83b9720326d4728cb5ee0fab5e5a0f9344d25292af1cf2b0c1c08": 1457481508,
    }
    if resource.stat().st_size != versions.get(hashlib.sha256(metadata).hexdigest()):
        raise ValueError("Already patched or unsupported resource files")

    pcm = mix(data)
    if hashlib.sha256(pcm).hexdigest() != "e7ae759184f579318088244b805c0fe233fd4462ad644598e66048077cb8dd7a":
        raise ValueError("Mix does not match preview A")

    # Preserve every existing stream. Redirect only path ID 3649 to the new bank.
    offset = (resource.stat().st_size + 31) & ~31
    audio = bank(pcm)
    raw = bytearray(metadata)
    start = 38563392
    if raw[start+4:start+12] != b"SEI_0253" or struct.unpack_from("<QQI", raw, start+68) != (91785312, 228320, 1):
        raise ValueError("Unexpected SEI_0253 metadata")
    struct.pack_into("<I", raw, start+12, 0)  # Decompress on load
    struct.pack_into("<QQI", raw, start+68, offset, len(audio), 0)  # PCM

    backup = data.parent / "seiko-rope-original"
    # Inherit the game directory's permissions on Windows. Private temp
    # directories otherwise leave the installed assets readable only by the installer.
    staged = data / (".seiko-rope-" + uuid.uuid4().hex)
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
    print("Installed SEI_0253. Original files saved in", backup)


def verify(path, pcm):
    env = UnityPy.load(str(path))
    clip = next(o.read() for o in env.objects if o.path_id == 3649)
    with wave.open(io.BytesIO(next(iter(clip.samples.values())))) as wav:
        if (wav.getnchannels(), wav.getframerate(), wav.getnframes()) != (2, 48000, 361661):
            raise ValueError("Wrong clip format")
        if wav.readframes(wav.getnframes()) != pcm:
            raise ValueError("Decoded mix does not match the approved preview")


if __name__ == "__main__":
    install(Path(sys.argv[1]).resolve())
