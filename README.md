# Corpse Party (2021) Patch

An unofficial patch for the Steam version of Corpse Party (2021), restoring missing audio, fixing bugs and introducing optional quality-of-life improvements.

[![Download](https://img.shields.io/badge/Download-v1.0.0-brightgreen?style=for-the-badge&logo=github)](https://github.com/funksh1n/corpse-party-2021-patch/releases/download/1.0.0/CorpseParty2021-Patch-v1.0.0.zip)

[Release notes](https://github.com/funksh1n/corpse-party-2021-patch/releases/tag/1.0.0) · [All releases](https://github.com/funksh1n/corpse-party-2021-patch/releases) · [Report a bug](https://github.com/funksh1n/corpse-party-2021-patch/issues)

**Current progress:**

&nbsp;&nbsp;&nbsp;&nbsp;☒&nbsp;&nbsp;Chapter 1  
&nbsp;&nbsp;&nbsp;&nbsp;☐&nbsp;&nbsp;Chapter 2  (work in progress)  
&nbsp;&nbsp;&nbsp;&nbsp;☐&nbsp;&nbsp;Chapter 3  
&nbsp;&nbsp;&nbsp;&nbsp;☐&nbsp;&nbsp;Chapter 4  
&nbsp;&nbsp;&nbsp;&nbsp;☐&nbsp;&nbsp;Chapter 5

## Installation

1. Download the latest patch using the button above.
2. Extract the contents of the ZIP file.
3. Close the game and run `Install.exe`.
4. Confirm that the correct game directory has been detected, or manually select `CorpseParty.exe`.
5. Click **Install** and wait for installation to complete.
6. Launch the game normally through Steam.

The installer automatically backs up your original game files.

### Requirements

- Steam version of Corpse Party (2021) for Windows.
- An unmodified installation of the game.
- At least 1.6 GB of available disk space.

> [!IMPORTANT]
> Windows SmartScreen may display a "Windows protected your PC" warning because the installer is unsigned.
> Please only download the patch from this repository's official Releases page.

## Uninstallation

1. Close the game.
2. Run `Uninstall.exe`.
3. Confirm the game directory and click **Uninstall**.

Your original game files will be restored. Save data will remain unaffected.

> [!WARNING]
> Do not delete the `CP2021-backup-v1` folder from your game directory.
> It contains the original files required for uninstallation.

## Features

- Bug fixes and restored audio based on the PSP and 3DS versions.
- Fullscreen mod, removing the decorative border and hiding HUD elements until the pause menu is opened.
- Optional sprinting and custom savepoints.
- Persistent settings between launches.

## Controls

| Key | Function |
| --- | --- |
| F2 | Toggle fullscreen mod |
| F9 | Toggle developer controls |
| F5 | Create savepoint |
| F6 | Load current savepoint |
| F7 | Load previous savepoint |
| Shift | Sprint |

The fullscreen mod is enabled by default and can be disabled with F2.
Developer controls are disabled by default and can be enabled with F9.

> [!NOTE]
> F5, F6, F7 and sprinting require developer controls to be enabled.
> Custom savepoints are experimental and may not always behave as expected. I recommend continuing to use the in-game saving system.

---

## Launch options

### `-devquickstart`

Skips the startup logos and title screen, loading directly into your most recent custom savepoint.

If no valid savepoint exists, the game starts normally.

Works independently of whether the F9 developer panel is enabled.

To enable it:

1. Right-click Corpse Party (2021) in your Steam library.
2. Select **Properties**.
3. Under **General → Launch Options**, enter `-devquickstart`.

Remove the launch option to restore normal startup behaviour.

> [!NOTE]
> This is an optional experimental feature intended primarily for
> testing and debugging.

## Development log

###### 2026/12/23

* saving is buggy, sometimes loads on start all wonky but f6 seems to fix it.  
wanted to do more but putting this on hold for now, since regarding the very first bug in the list (only naomi's line being heard when everyone's supposed to be saying は～い) codex can't bloody figure out how to play other people's lines while actually knowing what they are 
(first it didn't work, then it played a bunch of random lines, then tried parsing/enumerating which were what, then gave up)  

* edit: after giving up i came back and extracted all the lines and found which ones were supposed to go to that line, so that works now. currently figuring out why earthquake sounds cut short  

* PATCHED "In the intro, when "All Present" respond to Yui, you can only hear Naomi's line." 
(added lines **AYU_0066**, **MAY_0020**, **SAT_0034**, **SEI_0015**, **YOS_0013**, and **YUK_0012**. morishige doesn't seem to have a は～い line, and naomi's was already playing as **NAO_0022**. yui doesn't have this line, so not included)  

(it's worth noting from this point forward that part of what i'm doing is going through the files to see which line is supposed to play when, and comparing it against a 3ds playthrough. since it's a final recording i can't parse individual voices, so it's possible i make mistakes and put the wrong scream somewhere, but i think i'm right for now)

###### 2026/12/24

* fixed saving, now it doesn't continue playing previous music, stops screen shaking, and loads map correctly upon -devquickstart  

* PATCHED "During the earthquake, the sound of the floor breaking open cuts itself short." 
(retained sound effects **306** and **429** in the audio cache so Unity wouldn't unload them mid-playback during classroom map transitions)

* PATCHED "in the beginning when everyone screams after the floor breaks open, only Satoshi's voice can be heard" 
(added lines **MOR_0008**, **NAO_0027**, **AYU_0070**, **MAY_0023**, **SEI_0018**, **YOS_0016**, **YUI_0024**. **YUK_0015** was originally included, but i'm not actually sure this line was used in the final 3ds port, b/c at least including it here, it goes on noticeably longer than the rest)

* PATCHED "When they encounter the first corpse, Seiko's scream is cut off before it finishes." 
(moved seiko's scream to a separate audio source that wouldn't be cut off by naomi's next line)  

###### 2026/12/25

* PATCHED "The same issue occurs when "The Girls" scream, you can only hear Naomi." 
(added lines **AYU_0018**, **MAY_0000**, **SEI_0000** to already-existing **NAO_0000**)

* fixed a saving bug where previous character portrait would remain on-screen and the savepoint one wouldn't load

* PATCHED "when "All Present" [ayumi & mayu & naomi & seiko] gasp when they hear the door knocking, you only hear a single character." 
(removed **MAY_0003**, added **MAY_0003__9165** (mayu & ayumi), **SEI_0002**, **NAO_0004**. i tried using mayu's original line with **AYU_0023** but it sounded off, so opted for this)

* PATCHED "Seiko attempting to pry open the window in the first room is missing its creaking sounds." 
(layered **SEI_0025** (seiko grunting), **SE040** (creaking), and subtracted sounds from 3ds final recording to reshape into a rising swish-like movement)


* PATCHED "When Seiko attempts to say Naomi's name when hanging from the noose, a creaking rope SFX is missing." 
(**SEI_0253** now plays along with **SE040 - COP-SE_k014_rope_kisimi_Long_02**)

* PATCHED "Naomi's shrieks when getting hit more than once by the ghost in the Infirmary are missing." 
(**NAO_0252** is silent (or nearly, boosting didn't help), so subtracted from psp final recording ghost's "impact" sound and background infirmary music to isolate naomi's eek)

* PATCHED "Naomi grabbing the bucket full of maggots is missing sound when she tips them all out." 
(**SE062 - cop-se_k025** now plays alongside **NAO_0353**)

###### 2026/12/27

* PATCHED "During Wrong End 1, the sound of the scissors clanging against teeth is absent when Naomi's line says "*chortle* *choke*", though the snipping sound works just fine." 
(tried isolating that sound from the psp recording (subtracting naomi's line and the background music) and cleaning it up, layered pc's naomi line and bgm over it)

* PATCHED "In addition, another scissor noise is missing during "*gasp* *gurgle*"." 
(same as previous)

* PATCHED "Finally, various sounds are missing when she removes her own tongue." 
(same as previous, but added blood splattering sound **02 - SE208 - COP-SE_k116_chisibuki**)

* PATCHED no strings music playing after children's laughter and before the wrong end screen in Wrong End 1 
(restored **CORP-PC-016** after the blood drops)

**I HAVEN'T TESTED EVERY POSSIBLE ENDING! so it's possible this track is supposed to play elsewhere too. if it is, gimme a holler!**

* CREATED chapter 1 patch v1.0.0. successfully tested locally, unsure how nicely it'll play with other machines, but it *should* work

###### 2026/12/29

* PATCHED menu music cutting off as it looped (if chapter 4 was completed) 
(added like a 16th note to **CORP-PC-OP95**)

* PATCHED "After Yui reads the Heavenly Post at the beginning of Chapter 2, the door slam sound seems to be extremely quiet, to the point of being nearly inaudible." 
(boosted sliding door sound from **0.05** to **0.75** at position **1524**)

* PATCHED "Same as the earthquake being very quiet not too long afterwards." 
(boosted earthquake sound **SE307 - COP-SE007** from **0.05** to **0.75**)

* PATCHED "When Yoshiki picks up Kai Shimada's name tag in Chapter 2, Kai's voiceline cannot be heard, even though the backlog shows that it's supposed to have audio. This line worked correctly in the 3DS version." 
(**KTM_0000** is missing from the game's registered audio resources, so extracted line from 3ds audio) ... (i'm not sure which one is kai shimada is, but the bones at the very bottom of the group of bones yielded silence, so i assume this is it)

* PATCHED "examining the door to the basement shows a lowercase B in the description. and the principals name is spelled as "Yanagibori" instead of "Yanagihori", and Heavenly Host is written as "Tenjin", which isn't consistent with other descriptions."
(corrected capitalization, principal's name, and english translation of "tenjin" to "heavenly host")

###### 2026/12/31

* PATCHED "During Wrong End 1, the sounds of gravel being dumped on Yoshiki do not play correctly during his dialogue." (added gravel sounds appropriately to dialogue timing, boosted background ambience during this scene b/c it was quiet)

###### 2027/01/01

* PATCHED "When Naomi is squishing Seiko's face at the very beginning after Yuka shows up, Seiko's groaning actually cuts off as Yui says "All right, everybody! It's past seven...>" (seiko's 4-second groan **SEI_0005** now plays independently of yui's dialogue, allowing it to finish naturally without changing the scene's timing)

* PATCHED "When she sees the darkened stain in the lavatories, Ayumi's scream has odd behaviour, similar to Yoshiki's line restarting itself in Chapter 4 when she blows her nose on his shirt." (**YOS_0139** was already playing ayumi's scream before **AYU_0148** cut it off, synced textbox and red flashing to combined audio) **I'M NOT ON CHAPTER 4 YET SO I HAVEN'T LOOKED AT THE PART WHERE SHE BLOWS HER NOSE ON HIS SHIRT**

* PATCHED a custom savepoint bug w/ music timing (new tracks start from the beginning while checkpoint restoration preserves saved playback position)

* PATCHED a bug where yoshiki's sprite would disappear as it started running to ayumi's body (forces walking sprite to reload during transition before he kneels)

* PATCHED "During Wrong End 2, some of Yoshiki's gurgling lines at the end are missing some sort of gurgling blood SFX" (boosted **SE348** original pouring sound from **0.05** to **0.75**, isolated 3ds sounds and laid over following line)

* BOOSTED bathroom ambience in CH2 when the door opens before yoshiki starts saying "お、おい…" to match 3ds levels

###### 2027/01/02

* PATCHED a bug with custom savepoints where the game would freeze for a few seconds upon hitting Z immediately after the game loaded (waits for background asset loading to finish before entering the checkpoint)
