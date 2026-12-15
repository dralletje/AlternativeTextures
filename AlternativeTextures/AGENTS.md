# The mod's parts

The mod is split into projects, so the compiler keeps the parts apart. The build merges them into the one `AlternativeTextures.dll` that ships (ILRepack, in `AlternativeTextures.csproj`), so players and content packs see one mod.

| Project | What | May use |
|---|---|---|
| `Core/` | The texture registry (`TextureManager`, filled by `ContentPackLoaderMod` from content packs), identifiers and models, how a chosen texture is stored on a world object (`ModDataKeys`, `IPaintable` and `Paintables/`), where a tool aims and which presses are menu clicks (`Stardew/StardewExtensions.cs`) and the shared IDs (`Shared.cs`) | nothing of the mod |
| `Rendering/` | Draws world objects with their stored texture: the Harmony draw patches (`PatchDrawMod`) | Core |
| `Tools/` | The tools (`CustomToolMod`, `App/Tools`) and their menus (`App/UI`), and menu previews (`Framework/Draw.cs`) | Core |
| `AlternativeTextures.csproj` | The entry point (`ModEntry`), the API for other mods (`Api/`), console commands, the in-game tests | everything |

- The parts' entry classes (`ContentPackLoaderMod`, `PatchDrawMod`, `CustomToolMod`, `App`) take what they need in their constructor; `ModEntry` creates them. (They used to be built on DralMod, see `Archive/DralMod`.)
- General code that isn't about textures lives in `Packages/`, with its own tests where it can run without the game: `Dral.Stardew` (Tile, WorldTile, WorldObject and what's on a tile), `Dral.Stardew.Sprites` (what things look like, as data), `Dral.Extensions` (small .NET helpers), `Dral.Sprites` (sprites, rectangle helpers), and the UI packages.
- Pictures of things (the paint bucket's menu) are made in three steps. `DrawableWorldObject.From` describes the live object as plain data, deciding everything that depends on the world (season, neighbours). A `Sheet` is the texture: a pack's, or `GameSheet`. `Parts` says which rectangles go where; it's plain data in and out, so unit test it. `Tools/Framework/Draw.cs` picks the texture and adds what only the menu wants (fruit trees fully grown, all stages of a crop). `Packages/Dral.Stardew.Tests` compares each kind with what the game draws, so add new kinds there.
- `Packages/Dral.Stardew.Tests/run.sh` (`just test-drawing`) checks the descriptions against the game: it lets the game's own code draw a live object and compares the pixels with ours. Add every new kind there. It takes seconds, since it uses the game as a library, without SMAPI or a save.
- The mod only keeps skins and draws them. How and when something gets a skin is up to other mods, through `Api/`, so this mod has no settings (no `config.json`) for that. `../AlternativeTexturesRandom` is the first one: it only knows `Api/IAlternativeTexturesApi.cs`. Its in-game tests (`RandomTests.cs`) need `EXTRA_MODS=AlternativeTexturesRandom`, and then replace the others. The goal is to move `Tools` into a mod of its own that uses the API too.
- Rendering and Tools never use each other. What they share is the registry and the stored texture (the modData keys), both in Core.
- Supporting a new kind of world object takes a draw patch in Rendering and an `IPaintable` in Core (plus menu specifics in Tools, if any).
- Shared settings of the three part projects are in `Library.props`. Compiler polyfills (PolySharp and `Packages/Dral.Sprites/Source/Polyfills`) are in Core; Rendering and Tools see them through `InternalsVisibleTo`. The Prisms generator is only in Tools, where it's used.
- `RepackMod` merges everything the mod ships into `AlternativeTextures.dll`: the parts, the Dral packages, Newtonsoft.Json and System.Collections.Immutable. It keeps type names and debug info, so stack traces have line numbers. What the mod shares with the game and other mods (the game, MonoGame, SMAPI, Harmony, SkiaSharp) is never merged. The deployed mod is `AlternativeTextures.dll`, `manifest.json` and `i18n/`, nothing else.
- `RepackMod` runs before `AfterBuild`, because that's where ModBuildConfig deploys the mod, and it must deploy the merged dll. Deploying never removes files, so after a change in what's merged, clear the old dlls from `Mods/AlternativeTextures` (and `.test-mods/`).
