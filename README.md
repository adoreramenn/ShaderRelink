# shader relink
# DISCLAIMER: this is a vibecoded slop tushonka mod
it un-pinks your guns. how it does that is claudes plan, so don't expect much from me.

**to install:** newest zip from releases, extract into your SPT 5.0 folder, done.
icons load slowly the first time because they're all getting redrawn, just let it cook.

# why?
i put a gun mod on SPT 5.0 and half the attachments were bright fucking pink.
then i fixed that, and my kochevniks were sideways.

# questions nobody asked

#### why is everything pink?
5.0 moved a bunch of shaders around, so mods built for older versions go looking for ones that aren't there anymore. pink is just unity saying "wtf"
#### so what does this do about it?
when the game loads an item, this checks it for the broken shader, guesses which one it was supposed to have from its textures and name, and slaps the game's own version on it.

#### guesses??
yes. it's a pretty good guess, but if something looks slightly off, that's why.

#### what else does it fix?
modded guns that are tilted for no good reason, and modded guns with no muzzle flash. those get the stock one.

#### does it mess with my mods' files?
no, it all happens while the game is running. take it out and everything goes back to being pink.

#### it's fixed in my hands but the icon is still pink
the game saves item icons and will happily show you the old ones forever. this moves them out of the way once so they get redrawn.
to do it again, press F12, clear **Icons reset for version**, and restart.

#### what's this `live_old_<numbers>` folder?
your old icons, in `SPT_Runtime\user\sptappdata`. delete it if you want the space back.

#### my scope is still fucked
probably a magnified one from an old mod. that's missing scope shtuff, i cant fix it
claude's free go pollute an endangered duck habitat to fix it or something

#### what about lasers?
laser and light beams were getting the wrong kind of shader. 1.0.5 should fix it, but i haven't confirmed that yet.

#### can i turn parts of it off?
F12. **Enabled** needs a restart, and there are separate ones for **Straighten modded guns** and **Stock muzzle flash**.

#### how do i know it's doing anything?
every material it fixes gets listed in `BepInEx/LogOutput.log`, if you're into that sort of thing.

#### how do i build it?
.NET 10 SDK, an SPT install that's been launched at least once, and `dotnet build -c Release -p:SPTPath=<your SPT folder>`

#### can i steal this?
yes. it's [GPL-3.0](LICENSE), copyright (C) 2026 adoreramenn. if you share your version, you have to share the code and keep it GPL. glory be to FOSS!
