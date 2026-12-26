# Chapter 1 window creak

Seiko's first-room window pull uses SEI_0025. This asset patch replaces that clip wherever it plays. It keeps the 4.192-second duration, stereo channels and 48 kHz sample rate. Dialogue timing and voice controls stay with the game.

Close the game. From the patch repository, run these commands with Python 3.13 and the path to your installed CorpseParty_Data folder. Allow about 3 GB of free space for staging and backups.

```powershell
py -m pip install UnityPy==1.25.4 numpy
py patches/Restore-WindowCreak.py "D:\path\to\CorpseParty_Data"
```

The installer checks the original resources.assets and rebuilds the unshifted Rising Swish mix from the installed SEI_0025 and SE040. WindowRelease.zlib holds a zlib-compressed stereo signed 32-bit little-endian sample difference from that base mix, including the release reconstructed from the 3DS reference. The installer checks the PCM hash and decodes the staged clip before installation. It leaves Assembly-CSharp.dll alone.

To undo, close the game and copy both resources.assets and resources.resource from window-creak-original beside the game executable back into CorpseParty_Data. Keep the backup together and move it aside before reinstalling.

To test, play through Naomi's あたしだって知りたいわよ in the first room. Listen for the pull under Seiko's voice and the rising swish as she lets go.
