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
            if (placed is Chest && skins.GetSkin(placed) is null && skins.GetSkins(placed).FirstOrDefault() is { } skin)
                skins.SetSkin(placed, skin.Id);
    };
}
```

- [AlternativeTexturesRandom](../../AlternativeTexturesRandom) is a small mod made with it.
- `GetSkins` gives the skins for every season. In a season that isn't in a skin's `Seasons`, the thing has its normal look.
- Skins are stored on the thing itself, so they're saved and shared with other players. Trees and buildings may keep their old look for other players until those reload them.
- `GetSkin` is null when nothing was chosen yet. It's `"Default"` when someone chose the game's own look, so you can leave that alone.
- Wallpaper, floors and the mailbox aren't in the API yet.
