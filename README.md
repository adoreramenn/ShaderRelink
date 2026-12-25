# shader relink
# DISCLAIMER: this is a vibecoded slop tarkov mod
it un-pinks your guns. how it does that is between it and god, so don't expect much from me if you report a bug.

# Why the fuck did you make this?
i put a gun mod on SPT 5.0 and half the attachments were bright fucking pink.
then i fixed that, and my kochevniks were sideways.

turns out 5.0 moved a bunch of shaders around, so mods built for older versions go looking for ones that aren't there anymore. pink is just how unity tells you it gave up.

## Features
- gives pink modded items a real shader again
- straightens modded guns that are tilted for no good reason
- gives modded guns with no muzzle flash the stock one
- makes the game redraw your item icons, because it saves the pink ones and will happily show them to you forever
- doesn't touch any mod's files. it all happens while the game is running

## How it works
1. **waits for the game to load an item**.
2. **checks its materials** for the broken pink shader.
3. **guesses which shader it was supposed to have** from its textures and name.
4. **slaps the game's own version on it**.

yes, step 3 is a guess. it's a pretty good one, but if something looks slightly off, that's why.

## Requirements
- SPT 5.0
- at least one mod with pink shit in it, otherwise this does nothing for you

## Getting started
1. grab the newest zip from releases.
2. extract it into your SPT folder.
3. start the game. icons load slowly the first time because they're all getting redrawn, just let it cook.

## Settings
press F12 in game.
* **Enabled**: restart the game after changing this one
* **Straighten modded guns**
* **Stock muzzle flash**
* **Icons reset for version**: clear it to make the game redraw every icon on the next start

## Known issues
* magnified scopes from old mods can still be broken. that's missing scope code, not a shader, so this can't save them
* laser and light beams were getting the wrong kind of shader. 1.0.5 should fix it, but i haven't confirmed that yet
* your old icons don't get deleted, they get moved to a `live_old_<numbers>` folder in `SPT_Runtime\user\sptappdata`. delete it if you want the space back

every material it fixes gets listed in `BepInEx/LogOutput.log`, if you're into that sort of thing.

## Building it yourself
you need the .NET 10 SDK, and an SPT install that's been launched at least once.

`dotnet build -c Release -p:SPTPath=<your SPT folder>`
