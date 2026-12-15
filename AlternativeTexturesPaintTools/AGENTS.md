# The paint tools

A mod of its own: all it knows of Alternative Textures is its API (`Mod.Skins`) and `WorldObject` from `Dral.Stardew.dll`. Both come from the main mod, so never merge or deploy `Dral.Stardew.dll` here: the API wouldn't recognize its types.

| | |
|---|---|
| `Looks.cs` | What a thing looks like and can look like: skins from packs, and the game's own looks. The API calls all of those "Default"; which cabin or wallpaper it is, is read from and set on the game itself here |
| `Tools/` | The tools, and the patches that keep the game from using them itself (`ToolPatch`) |
| `CustomToolMod/` | Lets tool items handle their own button presses |
| `UI/` | The menus, and the pictures in them (`Preview.cs`) |

- The items are made by `Mods/AlternativeTexturesContentPatcher`. Item ids and the brush's modData keys are in people's saves, so those stay.
- The Scissors, Spray Can and Texture Catalogue are items that do nothing yet.
- Its in-game tests run after the main mod's: see `../AlternativeTextures/AGENTS.md`.
