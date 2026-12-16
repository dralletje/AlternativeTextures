# Incubator

Code that isn't about textures and could be a library, but isn't finished as one. The mods here are the only ones using it, it has no tests of its own (the mods' in-game tests cover it), and it can change at any time. What's in `../Packages` is further along.

| | What it does | Start with |
|---|---|---|
| `Dral.Stardew.SpriteSwap` | Lets the game draw a thing itself, but with other sprites | `SpriteSwap.In<Chest>(harmony, nameof(Chest.draw), ...)` |
| `Dral.Stardew.CustomTools` | Tools that handle their own button presses, instead of the game | `new CustomTools(helper).Start(harmony)`, then `Register` |
| `Dral.Stardew.Menus` | Menus made of `Dral.Layout` components, for mouse and controller, with a ready-made `GridMenu` | `LayoutMenu.Start(helper)` |
| `Dral.Stardew.InGameTests` | Runs tests inside the real game, also with a fake controller or a second player | `new TestRunner(...).Start()` |

A mod that uses one merges it into its own dll (`RepackMod` in its csproj), so that two mods can have different versions.
