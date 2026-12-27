# Chapter 1 release tools

Players should download the release ZIP and follow [the installation instructions](package/README.txt).

## Maintainer build

This is the source for packaging an existing patched Windows Steam build. A checkout alone cannot regenerate the developer DLL. Game binaries, original backups and generated payloads are excluded.

Use a private working copy with this directory next to `CorpseParty_Data`. The build expects these inputs relative to the game root.

| Path | Contents |
| --- | --- |
| `Chapter1-release/build/baseline.dll` | Developer Assembly-CSharp.dll before the F2/F9 release changes and strings fix. Build.ps1 checks the exact hash. |
| `CorpseParty_Data/Managed/patches/Assembly-CSharp.dll.steam-restored.bak` | Original Steam assembly |
| `checkpoint-media/UnityEngine.AudioModule.dll.original` | Original Unity audio module |
| `window-creak-original/resources.assets` and `resources.resource` | Original Steam resource pair |
| `CorpseParty_Data` | Patched resource pair, patched Managed/UnityEngine.AudioModule.dll and stock Managed/UnityEngine.CoreModule.dll |

Use Windows PowerShell, the 64-bit .NET Framework C# compiler, Mono.Cecil, and Python 3.11 or later with NumPy. Run `./Build.ps1 -CecilPath 'path\to\Mono.Cecil.dll'` from this directory. The output ZIP and SHA-256 checksum go here. Keep the four original files and patched inputs separate.

* `Controls.cs` merges the helpers from `View.cs` into the DLL. It includes the Wrong End 1 cue, so do not apply Restore-WrongEndStrings.cs again.
* `Build.py` generates the binary differences and hash manifest.
* `Patch.cs` handles validation, backups, staging and rollback. `Setup.cs` provides both installer windows.
* `Test.ps1` exercises the view logic with stand-ins and the localized event scripts. Use the optional installer test only in a disposable build workspace. It creates and modifies files in `build/Test Game`.

Before publishing, test the extracted ZIP on an unmodified copy and compare the installed files with the developer build. Check the game in play, then uninstall and verify the original hashes.
