# API for other mods

Alternative Textures keeps the skins from content packs and draws them. With this API your mod decides which skin something gets, and when.

1. Copy [IAlternativeTexturesApi.cs](IAlternativeTexturesApi.cs) into your mod.
2. Reference `Dral.Stardew.dll`, which comes with Alternative Textures and has `WorldObject`. Don't ship a copy of it, or the API won't recognize yours:
   ```xml
   <Reference Include="Dral.Stardew" HintPath="$(GameModsPath)/AlternativeTextures/Dral.Stardew.dll" Private="false" />
   ```
3. Add `PeacefulEnd.AlternativeTextures` to `Dependencies` in your `manifest.json`.
4. Ask SMAPI for it once the game has launched:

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
- Some skins move (`IsAnimated`). To draw one yourself, ask `GetCurrentTexture` for it each time: `GetTexture` has all the frames.
- Skins are stored on the thing itself, so they're saved and shared with other players.
- Every mod has its own choice, so you don't have to look out for other mods or for what the player painted. The highest priority goes first, then the mod that chose last. `"Default"` is a choice too: for the game's own look.
- Use `SkinPriority.Player` when the player chooses the skin, with a tool or a menu of your mod. That goes before everything that mods choose by themselves.
- `SetLocalSkin` is for skins that only this player should see. They aren't saved, so set them again when a save is loaded, and when the player enters a location.
- `GetSkin` is what something looks like now, and doesn't say who chose that. If you need to know what you did before, remember it in your mod: on the thing itself (`modData`), for example.
- When your mod is removed, its choices don't count anymore. They stay in the save, for when it's installed again. In multiplayer, they count when any of the players has your mod.

## Wallpaper, floors and the mailbox

These aren't objects in the game, so make a `WorldObject` for them:

```csharp
skins.SetSkin(new WorldObject.Wallpaper(house, roomId), skinId);
skins.SetSkin(new WorldObject.Floor(house, roomId), skinId);
skins.SetSkin(new WorldObject.Mailbox(Game1.getFarm()), skinId);

/// Everything on a tile that could have a skin, for example where the player clicks
foreach (var thing in new WorldTile(Game1.currentLocation, e.Cursor.Tile).GetWorldObjects())
    if (skins.GetSkins(thing).Count > 0) …
```
