using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using AlternativeTextures;
using AlternativeTexturesPaintTools.UI;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;

namespace AlternativeTexturesPaintTools.Tools;

/// Holds a look, and paints it on things of the same kind as the one it was copied from
class PaintBrushFilledTool(IModHelper helper, GenericTool tool) : ICustomTool
{
    internal const string KindKey = "AlternativeTextures.PaintBrush.Model";
    internal const string SkinKey = "AlternativeTextures.PaintBrush.Skin";
    internal const string GameLookKey = "AlternativeTextures.PaintBrush.GameLook";

    /// What brushes held before this was a mod of its own
    internal const string OldTextureKey = "AlternativeTextures.PaintBrush.Texture";

    readonly string? kind = tool.modData.GetValueOrNull(KindKey);
    readonly Look look = LookIn(tool);

    IAlternativeTexturesApi.ISkin? Skin => field ??= look is Look.Skin(var id) ? Mod.Skins.GetSkinById(id) : null;

    internal static Look LookIn(Item brush)
    {
        if (brush.modData.GetValueOrNull(SkinKey) is { } skinId)
            return skinId is Look.Default ? new Look.OfGame(brush.modData.GetValueOrNull(GameLookKey)) : new Look.Skin(skinId);

        try
        {
            if (brush.modData.GetValueOrNull(OldTextureKey) is { } json)
            {
                var old = JsonDocument.Parse(json).RootElement;
                var owner = old.GetProperty("Owner").GetString()!;
                var variation = old.GetProperty("Variation").GetInt32();
                return (owner, variation) switch
                {
                    ("Stardew.Default", -1) => new Look.OfGame(),
                    ("Stardew.Default", _) => new Look.OfGame(variation.ToString()),
                    (_, -1) => new Look.OfGame(owner),
                    _ => new Look.Skin($"{owner}.{brush.modData.GetValueOrNull(KindKey)}_{variation}"),
                };
            }
        }
        catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            Console.Log($"Can't read what's on the paint brush: {error.Message}");
        }
        return new Look.OfGame();
    }

    //////////////////////////////////

    public IDisposable? Start()
    {
        helper.Events.Display.RenderedWorld += OnRenderedWorld;
        return new ActionDisposable(() => helper.Events.Display.RenderedWorld -= OnRenderedWorld);
    }

    static List<(WorldObject Thing, string Kind)> PaintablesAt(WorldTile tile) =>
        [
            .. tile.GetWorldObjects()
                .Select(thing => (thing, kind: Mod.Skins.GetKind(thing)))
                .Where(x => x.kind is not null)
                .Select(x => (x.thing, x.kind!)),
        ];

    static bool IsPaintPail(WorldTile tile) =>
        tile.Location.getObjectAtTile(tile.X, tile.Y)?.QualifiedItemId == ToolIds.PAINTPAIL;

    public void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        var tile = Game1.player.ActiveTargetTile;
        /// Don't show any outline when hovering over the Paint Pail
        if (IsPaintPail(tile))
            return;

        var paintables = PaintablesAt(tile);
        if (paintables.Count is 0)
            return;

        var target = paintables.FirstOrDefault(x => x.Kind == kind).Thing;

        var positionOnScreen = Game1.GlobalToLocal(Game1.viewport, tile.ToVector2() * Game1.tileSize).ToPoint();
        (StardewSprites.PlacementSquare.MultiplyColor(target is not null ? Color.Green : Color.Red * 0.7f) as IDraw).Draw(
            e.SpriteBatch,
            new Rectangle(positionOnScreen.X, positionOnScreen.Y, Game1.tileSize, Game1.tileSize)
        );

        if (target is WorldObject.TerrainFeature || Skin is not { } skin)
            return;
        var season = Game1.currentLocation.GetSeason();
        if ((target is null ? skin.GetTexture(season) : skin.GetCurrentTexture(target, season)) is not { } texture)
            return;

        /// Flooring has a sheet with every way it can connect: one tile of it is enough
        var size = kind?.StartsWith("Flooring_") is true ? new Point(16, 16) : skin.SpriteSize;
        e.SpriteBatch.Draw(
            texture,
            new Rectangle(
                positionOnScreen.X + Game1.tileSize - (size.X * Game1.pixelZoom),
                positionOnScreen.Y + Game1.tileSize - (size.Y * Game1.pixelZoom),
                size.X * Game1.pixelZoom,
                size.Y * Game1.pixelZoom
            ),
            new Rectangle(0, 0, size.X, size.Y),
            Color.White * (target is not null ? 0.7f : 0.3f)
        );
    }

    public IEnumerator<bool> OnButton(ButtonPressedEventArgs e)
    {
        if (e.Button is SButton.MouseRight)
        {
            if (CopyFrom(new WorldTile(Game1.currentLocation, e.Cursor.Tile)) is { } item)
                Game1.player.Items[Game1.player.CurrentToolIndex] = item;
            yield return true;
        }
        else if (e.Button.IsUseToolButton())
        {
            var tile = Game1.player.ActiveTargetTile;
            /// Also when there's nothing here. Not sure about this yet, but I think we can make it a bit more ergonomic this way
            if (IsPaintPail(tile) || (tile.Location.getObjectAtTile(tile.X, tile.Y) is null && PaintablesAt(tile).Count is 0))
            {
                Game1.player.Items[Game1.player.CurrentToolIndex] = PaintBrushEmptyTool.CreateItem();
                yield return false;
            }
            else
            {
                while (true)
                {
                    PaintOn(Game1.player.ActiveTargetTile);
                    yield return true;
                }
            }
        }
    }

    ////////////////////////////////////////////

    /// Doesn't do anything if nothing here is of the right kind
    internal void PaintOn(WorldTile tile) => PaintablesAt(tile).FirstOrDefault(x => x.Kind == kind).Thing?.Apply(look);

    /// A brush with the look of what's on this tile, or null when there's nothing to copy
    public static Item? CopyFrom(WorldTile tile)
    {
        if (PaintablesAt(tile) is not [var (thing, kind), ..])
            return null;

        var look = thing.CurrentLook;
        var brush = ItemRegistry.Create(ToolIds.PAINT_BRUSH_FILLED_ID);
        brush.modData[KindKey] = kind;
        brush.modData[SkinKey] = look.SkinId;
        if (look is Look.OfGame({ } gameLook))
            brush.modData[GameLookKey] = gameLook;
        return brush;
    }
}
