# Fast development savepoints

## In-game keyboard controls

The game assembly now includes live developer savepoints while a chapter is running:

| Key | Action |
| --- | --- |
| F5 | Capture the current live game state. The previous current state moves to the previous checkpoint. |
| F6 | Reload the current checkpoint in the running game. |
| F7 | Reload the previous checkpoint in the running game. |
| F9 | Show or hide the controls and enable or disable F5–F7. |
| Hold Shift | Run faster while developer controls are enabled. |

F5 writes two separate checkpoint files (`CPDEV_CURRENT.bin` and `CPDEV_PREVIOUS.bin`) through the game's save system. It only captures at idle map control, outside dialogue, events, and CGs, because the save format cannot resume those event states safely. A rejected F5 press leaves both existing checkpoints unchanged and shows a status message. The checkpoints are separate from normal numbered slots, survive closing and reopening the game, and load automatically into the developer controls when you enter a chapter. F5–F7 only work while the controls are enabled with F9 and visible. F9 always works, so it can re-enable the controls after they are hidden. Each key press shows a short status message. F6/F7 use the game's map backup-load path to refresh the running map.

## Skip logos and boot into the current checkpoint

To skip the logo and title screens and start the current developer checkpoint directly, set Steam's launch option to:

```text
-devquickstart
```

In Steam, open Corpse Party's **Properties → General → Launch Options** and enter that option. The game still performs its required initialization and loads the chapter, but bypasses the logo and title phases. It falls back to the normal startup if no valid `CPDEV_CURRENT` checkpoint exists. Remove the launch option to return to normal startup.

`dev-savepoints.ps1` keeps named copies of the game's serialized save files outside the game's normal save slots. The game writes saves under `%APPDATA%\CorpseParty`; this helper stores checkpoints in `dev-savepoints\` beside the game executable.

## Capture a checkpoint

1. In the game, save to a normal slot once (for example, Chapter 1 slot 1).
2. Exit the game cleanly.
3. Run from PowerShell in this folder:

   ```powershell
   .\dev-savepoints.ps1 Save hallway CPCAP1DATA01
   ```

The checkpoint contains the chosen `.bin` save and a copy of `CPSYSTEM.bin` when present. Checkpoint names can use letters, digits, `_`, `-`, and `.`. The game must be closed during capture so it cannot overwrite the file while it is copied.

## Restore and restart quickly

After changing/testing code, run:

```powershell
.\dev-savepoints.ps1 Restore hallway CPCAP1DATA01 -Restart
```

This restores the checkpoint into its original game slot and starts `CorpseParty.exe`. Load that slot from the game's Continue menu. Without `-Restart`, it only restores the files. To see saved checkpoints:

```powershell
.\dev-savepoints.ps1 List
```

## Scope

The save format stores the game's serialized `GameBackupData`. Capturing a new checkpoint therefore requires the game to write a normal save first; copying files cannot capture unsaved live memory. Loading a checkpoint still uses the game's own Continue flow, which rebuilds Unity's runtime state correctly. This helper makes the checkpoint independent from later overwrites of that slot and avoids navigating back to the original save point. It does not make the game reload a checkpoint while already running.

The game prefers Steam Remote Storage when Steam Cloud has a copy of the same slot. If a restore appears to load an older version, close the game, temporarily disable Steam Cloud for Corpse Party in Steam's Properties, restore again, then launch and load the slot. Re-enable Cloud after the test if desired. Keep the game closed while switching Cloud so Steam cannot sync over the restored file.
