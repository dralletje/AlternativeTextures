# The mod's parts

The mod is split into projects, so the compiler keeps the parts apart. The build merges them into the one `AlternativeTextures.dll` that ships (ILRepack, in `AlternativeTextures.csproj`), so players and content packs see one mod.

| Project | What | May use |
|---|---|---|
| `Core/` | The texture registry (`TextureManager`, filled by `ContentPackLoaderMod` from content packs), identifiers and models, how a chosen texture is stored on a world object (`ModDataKeys`, `IPaintable` and `Paintables/`), drawable kinds of world objects (`Drawing/`), where a tool aims and which presses are menu clicks (`Stardew/StardewExtensions.cs`) and the shared IDs (`Shared.cs`) | nothing of the mod |
| `Rendering/` | Draws world objects with their stored texture: the Harmony draw patches (`PatchDrawMod`) | Core |
| `Tools/` | The tools (`CustomToolMod`, `App/Tools`) and their menus (`App/UI`), and menu previews (`Framework/Draw.cs`) | Core |
| `AlternativeTextures.csproj` | The entry point (`ModEntry`), console commands, the in-game tests | everything |

- The parts' entry classes (`ContentPackLoaderMod`, `PatchDrawMod`, `CustomToolMod`, `App`) take what they need in their constructor; `ModEntry` creates them. (They used to be built on DralMod, see `Archive/DralMod`.)
- General code that isn't about textures lives in `Packages/`, with its own tests where it can run without the game: `Dral.Stardew` (Tile, WorldTile, WorldObject and what's on a tile), `Dral.Extensions` (small .NET helpers), `Dral.Sprites` (sprites, rectangle helpers), and the UI packages.
- Rendering and Tools never use each other. What they share is the registry and the stored texture (the modData keys), both in Core.
- Supporting a new kind of world object takes a draw patch in Rendering and an `IPaintable` in Core (plus menu specifics in Tools, if any).
- Shared settings of the three part projects are in `Library.props`. Compiler polyfills (PolySharp and `Packages/Dral.Sprites/Source/Polyfills`) are only in Core; the others see them through `InternalsVisibleTo`. That way the merge finds each type once. The Prisms generator is only in Tools, where it's used.
- `RepackMod` runs before `AfterBuild`, because that's where ModBuildConfig deploys the mod, and it must deploy the merged dll.
