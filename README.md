# alpha meds
# DISCLAIMER: this is a vibecoded slop tarkov mod
expect bugs, and expect me to have no fucking clue what's going on if you report one.

# Why the fuck did you make this?
because healing in the tarkov alpha was better. you clicked a med, a bar filled up, you were healed.
now your guy has to put his gun away and act out an entire episode of house on themselves while someone is shooting at them.

so this puts it back the way it was. for SPT 5.0, singleplayer only.

## Features
- no healing animations. you get an action bar and your gun stays in your hands
- use several meds at once
- works from the inventory ("use", "use all", dropping a med on a body part) and from quick slots
- loading and unloading mags in raid is instant
- surgery kits and splints don't stop you from moving
- only affects you. bots still heal and load the slow way, sucks for them

it is NOT a cheat menu. use times, healing amounts and resource costs are the same as normal SPT 5.0.

## How it works
1. you use a med.
2. the bar fills up for as long as the med normally takes.
3. you're healed. that's it, that's the mod.

two meds can't treat the same body part at once, same as the alpha. painkillers and stims don't care about that rule.
moving or dropping a med while you're using it cancels it.

## Requirements
- SPT 5.0. it will NOT work on 4.x, don't even try

## Getting started
1. grab the newest zip from releases. not the "source code" one, the other one.
2. extract it into your SPT folder.
3. go get shot.

## Settings
press F12 in game.
* **Enabled**: does what it says
* **Show action bar**
* **One med per body part**: turn it off if you want to stack everything on one leg
* **Free movement**: the surgery kit and splint thing
* **Food and drink too**: skips those animations as well. off by default
* **Instant magazine loading** / **Instant magazine unloading**

## Known issues
* instant mags do NOT work in 1.1.0 and 1.2.0. use 1.2.1, which does it a completely different way
* 1.2.1's instant mags haven't been properly confirmed in a raid yet, so good luck!

## Building it yourself
you need the .NET 10 SDK, and an SPT install that's been launched at least once.

`dotnet build -c Release -p:SPTPath=<your SPT folder>`
