# Shader Relink

For SPT 5.0. Fixes modded items that show up solid pink because their bundles were built for an older game version.
Finds the game shader each material was made for and assigns it while the game runs. Doesn't change any mod's files.

Also straightens modded guns that are tilted in icons and previews, and gives guns without a muzzle flash the stock one.

Install: extract into your SPT folder. The old item icons are moved aside once, so the game draws new ones.

Each fixed material is listed once in `BepInEx/LogOutput.log`.

Build: `dotnet build -c Release -p:SPTPath=<your SPT folder>` with the .NET 10 SDK.
