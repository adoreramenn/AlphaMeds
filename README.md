# Alpha Meds

For SPT 5.0. Healing works like it did in the Tarkov alpha: no hands animation, an action bar instead, and several meds at once.

- Works from the inventory ("Use", "Use all", dropping a med on a body part) and from quick slots.
- Your weapon stays in your hands.
- Use times, healing amounts and resource costs are the same as in SPT 5.0.
- Two meds can't treat the same body part at once, like in the alpha. Painkillers and stims are not limited.
- Moving or dropping a med while it's being used stops it.
- Loading and unloading magazines in raid is instant.
- Only affects you. Bots heal and load as usual.

## Install

Extract the zip into your SPT folder. The mod goes to `BepInEx/plugins/AlphaMeds/AlphaMeds.dll`.

## Settings (F12)

- **Enabled**
- **Show action bar**
- **One med per body part**
- **Free movement**: surgery kits and splints don't stop you from moving
- **Food and drink too**: off by default
- **Instant magazine loading**
- **Instant magazine unloading**

## Build

`dotnet build -c Release -p:SPTPath=<your SPT folder>` with the .NET 10 SDK. SPT must have been launched once.
