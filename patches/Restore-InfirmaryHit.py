"""Restore Naomi's silent infirmary reaction from the approved PSP extraction."""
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
    # Accept the original game or the existing Seiko window patch.
    versions = {
        "ed4f51019e8f27d20330aea2b99d2abd97d5a77e2222cb7226fbc75589044819": 1456676554,
        "b410185f1ff83b9720326d4728cb5ee0fab5e5a0f9344d25292af1cf2b0c1c08": 1457481508,
    }
    if resource.stat().st_size != versions.get(hashlib.sha256(metadata).hexdigest()):
        raise ValueError("Already patched or unsupported resource files")

    with wave.open(str(Path(__file__).with_name("NAO_0252.wav"))) as wav:
        pcm = wav.readframes(wav.getnframes())
    if hashlib.sha256(pcm).hexdigest() != "39d7906f03ebf971c5adc9f2526580f3e3505a5bb2c4873c1e24dd6c5d1d9a70":
        raise ValueError("Expected the softer cleanup of Naomi's PSP shriek")

    # Preserve every existing stream. Redirect only path ID 6598 to the new bank.
    offset = (resource.stat().st_size + 31) & ~31
    audio = bank(pcm)
    raw = bytearray(metadata)
    start = 38826912
    if raw[start+4:start+12] != b"NAO_0252" or struct.unpack_from("<QQI", raw, start+68) != (464193760, 6816, 1):
        raise ValueError("Unexpected NAO_0252 metadata")
    struct.pack_into("<I", raw, start+12, 0)  # Decompress on load
    struct.pack_into("<QQI", raw, start+68, offset, len(audio), 0)  # PCM

    backup = data.parent / "infirmary-hit-original"
    # Inherit the game directory's permissions on Windows. Private temp
    # directories otherwise leave the installed assets readable only by the installer.
    staged = data / (".infirmary-hit-" + uuid.uuid4().hex)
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
    print("Installed NAO_0252. Original files saved in", backup)


def verify(path, pcm):
    env = UnityPy.load(str(path))
    clip = next(o.read() for o in env.objects if o.path_id == 6598)
    with wave.open(io.BytesIO(next(iter(clip.samples.values())))) as wav:
        if (wav.getnchannels(), wav.getframerate(), wav.getnframes()) != (2, 48000, 31098):
            raise ValueError("Wrong clip format")
        if wav.readframes(wav.getnframes()) != pcm:
            raise ValueError("Decoded mix does not match the approved extraction")


if __name__ == "__main__":
    install(Path(sys.argv[1]).resolve())
