Corpse Party (2021) | Chapter 1 patch | v1.0.0
Unofficial Windows Steam release

Installation
1. Close the game. Use a clean Steam installation and keep a copy of your saves.
2. Extract the whole ZIP to a writable folder. Keep Chapter1.dat beside Install.exe.
3. Run Install.exe. If needed, choose CorpseParty.exe with Browse.
4. Click Install and wait for verification. Allow at least 1.6 GB of free space.
5. Start the game through Steam.

The installer checks four original files. If the check fails, confirm the game
folder and build. Back up existing mods before using Steam file verification.
The installer requires Windows with .NET Framework 4.5 or later. It is unsigned.

Controls during gameplay
F2 switches between a clear map view and the original frame with gameplay HUD.
The first launch uses the clear view. Press Esc to see the HUD in the pause menu.
The framed view fits the complete 16:9 picture inside the opening.
F2 does not change the Windows display mode or resolution.

F9 toggles the experimental checkpoint panel and sprinting together.
They start off on the first launch. With F9 enabled, hold either Shift key to run.
F5 captures a checkpoint and moves the previous capture to the older slot.
F6 loads the latest checkpoint. F7 loads the older checkpoint.
F9 disables the panel, checkpoint hotkeys and sprint without erasing checkpoints.
Both choices are saved when changed and restored on later launches.
To reset both, close the game and remove only CP2021-display-tools.bin from
the game's Unity persistent data folder beside the runtime checkpoint files.
The optional Steam launch argument -devquickstart requests the latest checkpoint
on startup even if the panel is off. Remove the argument for a normal launch.
Keep regular in-game saves. Checkpoint restoration during events is experimental.

Uninstall
Close the game and run Uninstall.exe. Choose the same game folder.
Keep CP2021-backup-v1 in the game directory until removal finishes.
Uninstall verifies the patch and backups. Save files and checkpoints are left alone.
If another mod or update changed the files, automatic removal stops. Back up
your changes before recovering manually. The original Assembly-CSharp.dll and
UnityEngine.AudioModule.dll belong in CorpseParty_Data\Managed. The original
resources.assets and resources.resource belong in CorpseParty_Data.
Do not mix backups from different game versions.
