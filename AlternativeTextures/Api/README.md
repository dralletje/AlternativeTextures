# API for other mods

Alternative Textures keeps the skins from content packs and draws them. With this API your mod decides which skin something gets, and when.

1. Copy [IAlternativeTexturesApi.cs](IAlternativeTexturesApi.cs) into your mod.
2. Add `PeacefulEnd.AlternativeTextures` to `Dependencies` in your `manifest.json`.
3. Ask SMAPI for it once the game has launched:

```csharp
public override void Entry(IModHelper helper)
{
    helper.Events.GameLoop.GameLaunched += (_, _) =>
        skins = helper.ModRegistry.GetApi<IAlternativeTexturesApi>("PeacefulEnd.AlternativeTextures");

    /// Every new chest gets the first skin there is
    helper.Events.World.ObjectListChanged += (_, e) =>
    {
        if (!Context.IsMainPlayer || skins is null)
            return;
        foreach (var (_, placed) in e.Added)
            if (placed is Chest && skins.GetSkins(placed).FirstOrDefault() is { } skin)
                skins.SetSkin(placed, skin.Id);
    };
}
```

- [AlternativeTexturesRandom](../../AlternativeTexturesRandom) and [AlternativeTexturesOutfits](../../AlternativeTexturesOutfits) are small mods made with it.
- Packs can say what a skin is for with `Keywords`, which you get with `ISkin.Keywords`. Give yours a prefix, like `Daily:Rain`: players also search on keywords, so packs already have all sorts.
- `GetSkins` gives the skins for every season. In a season that isn't in a skin's `Seasons`, the thing has its normal look.
- Skins are stored on the thing itself, so they're saved and shared with other players. Trees and buildings may keep their old look for other players until those reload them.
- Every mod has its own choice, so you don't have to look out for other mods or for what the player painted. What the player chose goes first, then the mod that chose last. `"Default"` is a choice too: for the game's own look.
- Use `SetPlayerSkin` instead when the player chooses the skin, with a tool or a menu of your mod.
- When your mod is removed, its choices don't count anymore. They stay in the save, for when it's installed again. In multiplayer, this is about the mods of the host.

## Wallpaper, floors and the mailbox

These aren't objects in the game. Describe them with a `WorldObject`, from the `Dral.Stardew.dll` that comes with Alternative Textures:

```csharp
skins.SetSkin(new WorldObject.Wallpaper(house, roomId), skinId);
skins.SetSkin(new WorldObject.Floor(house, roomId), skinId);
skins.SetSkin(new WorldObject.Mailbox(Game1.getFarm()), skinId);

/// Everything on a tile that could have a skin, for example where the player clicks
foreach (var thing in new WorldTile(Game1.currentLocation, e.Cursor.Tile).GetWorldObjects())
    if (skins.GetSkins(thing).Count > 0) …
```

Reference that dll in your project, but don't ship a copy of it, or the API won't recognize your `WorldObject`s:

```xml
<Reference Include="Dral.Stardew" HintPath="$(GameModsPath)/AlternativeTextures/Dral.Stardew.dll" Private="false" />
```
