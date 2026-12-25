# corpse-party-2021-patch

###### 2026/12/23

-devquickstart
skips logos & title, goes straight to latest checkpoint (if missing/invalid, game starts normally)  

f5 save  
f6 load current save  
f7 load previous save  
f9 show dev controls  
shift run  

* saving is buggy, sometimes loads on start all wonky but f6 seems to fix it.  
wanted to do more but putting this on hold for now,  
* since the very first bug in the list (only naomi's line being heard when everyone's supposed to be saying は～い) codex can't bloody figure out how to play other people's lines while actually knowing what they are.  
* (first it didn't work, then it played a bunch of random lines, then tried parsing/enumerating which were what, then gave up)  

* edit: after giving up i came back and extracted all the lines and found which ones were supposed to go to that line, so that works now. currently figuring out why earthquake sounds cut short  

* patched "In the intro, when "All Present" respond to Yui, you can only hear Naomi's line. The same issue occurs when "The Girls" scream, you can only hear Naomi. And once again, when "All Present" gasp when they hear the door knocking, you only hear a single character. Finally, when "Everyone" screams as the floor opens, only Satoshi can be heard."  
* (by adding lines **AYU_0066**, **MAY_0020**, **SAT_0034**, **SEI_0015**, **YOS_0013**, and **YUK_0012**. morishige doesn't seem to have a は～い line, and naomi's was already playing as **NAO_0022**. yui doesn't have this line, so not included)  

(it's worth noting from this point forward what i'm doing is going through the files to see which line is supposed to play when, and comparing it against a 3ds playthrough, since a 3ds playthrough i can't parse individual voices from it's possible i make mistakes and put the wrong scream somewhere, but i think i'm right)

###### 2026/12/24

* fixed saving, now it doesn't continue playing previous music, stops screen shaking, and loads map correctly upon -devquickstart  

* patched "During the earthquake, the sound of the floor breaking open cuts itself short."  
(by retaining sound effects **306** and **429** in the audio cache so Unity wouldn't unload them mid-playback during classroom map transitions)

* patched "in the beginning when everyone screams after the floor breaks open, only Satoshi's voice can be heard"  
(by adding lines **MOR_0008**, **NAO_0027**, **AYU_0070**, **MAY_0023**, **SEI_0018**, **YOS_0016**, **YUI_0024**. **YUK_0015** was originally included, but i'm not actually sure this line was actually used in the final 3ds port, i don't hear it)

* patched "When they encounter the first corpse, Seiko's scream is cut off before it finishes."  
(moved seiko's scream to a separate audio source that wouldn't be cut off by naomi's next line)  

** i just read the rest of the first bug mentioned, i only patched the part where you only hear naomi's line, i didn't try the rest of "the girls" scream and such.
