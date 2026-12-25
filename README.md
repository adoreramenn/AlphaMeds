# alpha meds
# DISCLAIMER: this is a vibecoded slop tushonka mod
expect bugs, and expect me to have no fucking clue what's going on if you report one.

# why?
because healing in the tushonka alpha was better. you clicked a med, a bar filled up, you were healed.
now your guy has to put his gun away and act out an entire episode of house on themselves while someone is shooting at them.

so this puts it back the way it was. for SPT 5.0, singleplayer only.

## what changes

| | normal SPT 5.0 | with this |
|---|---|---|
| healing | full animation, gun goes away | action bar, gun stays in your hands |
| meds at once | one | several |
| surgery kits and splints | slow you down | walk it off |
| loading and unloading mags in raid | go make a coffee | instant |
| how long meds take | normal | the same |
| how much they heal | normal | the same |
| bots | slow | still slow, sucks for them |

so no, it's NOT a cheat menu. okay, the mags are a little bit of a cheat menu.

## the rules
- one med per body part at a time, same as the alpha. painkillers and stims don't care
- moving or dropping a med while you're using it cancels it
- works from the inventory and from quick slots

## installing it
grab the newest zip from releases (not the "source code" one), extract it into your SPT folder, go get shot.

SPT 5.0 only. it will NOT work on 4.x, don't even try.

## F12 settings
* **Enabled**: does what it says
* **Show action bar**
* **One med per body part**: turn it off if you want to stack everything on one leg
* **Free movement**: the surgery kit and splint thing
* **Food and drink too**: skips those animations as well. off by default
* **Instant magazine loading** / **Instant magazine unloading**

## what's broken
instant mags do NOT work in 1.1.0 and 1.2.0. 1.2.1 does it a completely different way, but i haven't properly confirmed it in a raid yet, so good luck!

<details>
<summary>building it yourself</summary>

you need the .NET 10 SDK, and an SPT install that's been launched at least once.

`dotnet build -c Release -p:SPTPath=<your SPT folder>`
</details>

copyright (C) 2026 adoreramenn. [GPL-3.0](LICENSE), so do what you want with it, but if you share your version, share the code too.
