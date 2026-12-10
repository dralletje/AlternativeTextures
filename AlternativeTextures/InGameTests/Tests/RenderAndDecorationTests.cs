#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using AlternativeTextures.Framework.Paintables;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Locations;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTextures.InGameTests.Tests;

static class RenderTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("Render: Flatten mid-draw keeps the game's render target and copies pixels exactly", FlattenMidDraw),
            new("Render: Flatten of a rotated sprite isn't cut off", FlattenRotated),
        ];

    static IEnumerable<Wait> FlattenMidDraw(TestContext ctx)
    {
        var device = Game1.graphics.GraphicsDevice;
        var source = new Rectangle(0, 0, 16, 16);
        RenderTargetBinding[] before = [], after = [];
        Texture2D? flattened = null;

        /// This is what BuildingPatch does from inside a draw call
        yield return Wait.DuringDraw(() =>
        {
            before = device.GetRenderTargets();
            flattened = Game1.mouseCursors.Clip(source).Flatten(device);
            after = device.GetRenderTargets();
        });
        ctx.Defer(() => flattened?.Dispose());

        ctx.Note(before.Length == 0 ? "Game draws straight to the back buffer" : $"Game draws into {before.Length} render target(s)");
        ctx.Equal(before.Length, after.Length, "Number of bound render targets after Flatten");
        for (var i = 0; i < before.Length; i++)
            ctx.True(ReferenceEquals(before[i].RenderTarget, after[i].RenderTarget), $"Render target {i} is the same object after Flatten");

        var texture = ctx.NotNull(flattened, "Flattened texture");
        ctx.Equal((16, 16), (texture.Width, texture.Height), "Flattened size");

        var expected = PixelsOf(Game1.mouseCursors, source);
        var actual = PixelsOf(texture);
        for (var y = 0; y < 16; y++)
            for (var x = 0; x < 16; x++)
                ctx.Equal(expected(x, y), actual(x, y), $"Pixel ({x}, {y})");
    }

    static IEnumerable<Wait> FlattenRotated(TestContext ctx)
    {
        var device = Game1.graphics.GraphicsDevice;
        /// 16 x 32, a quarter turn around its bottom centre (like a sapling): visually 32 x 16
        var sprite = Game1.mouseCursors.Clip(new Rectangle(0, 0, 16, 32)).Rotate(MathF.PI / 2, new Vector2(8, 32));
        ctx.Equal((16, 32), (sprite.Width, sprite.Height), "Layout size ignores the rotation");

        Texture2D? flattened = null;
        yield return Wait.DuringDraw(() => flattened = sprite.Flatten(device));
        ctx.Defer(() => flattened?.Dispose());

        var texture = ctx.NotNull(flattened, "Flattened texture");
        ctx.Equal((32, 16), (texture.Width, texture.Height), "Flattened size covers the rotated sprite");
    }
}

/// Wallpaper and floors from content packs, applied in the farmhouse.
static class DecorationTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("Decorations: pack wallpaper is applied, registered, and drawn from index 0", Wallpaper),
            new("Decorations: pack floor is applied, registered, and drawn from index 0", Floor),
        ];

    static IEnumerable<Wait> GoHome(TestContext ctx, Action<FarmHouse> then)
    {
        var home = Utility.getHomeOfFarmer(Game1.player);
        foreach (var wait in WarpTo(home, home.getEntryLocation()))
            yield return wait;
        then(home);
    }

    static IEnumerable<Wait> Wallpaper(TestContext ctx) =>
        Decoration(
            ctx,
            ModelIdentifier.Wallpaper,
            home => home.appliedWallpaper.Keys.FirstOrDefault(),
            (home, room) => home.appliedWallpaper.TryGetValue(room, out var value) ? value : null,
            (home, room, value) => home.SetWallpaper(value, room),
            (home, room) => new WallpaperDecorationPaintable(home, room),
            /// Wallpaper index 0 uses tiles 0, 16 and 32 (one column, three rows) of a 16-wide sheet
            expectedTiles: [0, 16, 32]
        );

    static IEnumerable<Wait> Floor(TestContext ctx) =>
        Decoration(
            ctx,
            ModelIdentifier.Floor,
            home => home.appliedFloor.Keys.FirstOrDefault(),
            (home, room) => home.appliedFloor.TryGetValue(room, out var value) ? value : null,
            (home, room, value) => home.SetFloor(value, room),
            (home, room) => new FloorDecorationPaintable(home, room),
            /// Floor index 0 uses tiles 0, 1, 16 and 17 (2 x 2) of a 16-wide sheet
            expectedTiles: [0, 1, 16, 17]
        );

    static IEnumerable<Wait> Decoration(
        TestContext ctx,
        ModelIdentifier modelIdentifier,
        Func<FarmHouse, string?> pickRoom,
        Func<FarmHouse, string, string?> read,
        Action<FarmHouse, string, string> write,
        Func<FarmHouse, string, IPaintable> paintableFor,
        int[] expectedTiles
    )
    {
        var model =
            AlternativeTextures.textureManager.GetAllTextures().FirstOrDefault(t => t.ForModel == modelIdentifier && t.Season == Game1.season)
            ?? throw ctx.Skip($"No {modelIdentifier} textures loaded");

        FarmHouse? home = null;
        foreach (var wait in GoHome(ctx, h => home = h))
            yield return wait;
        var location = home!;

        var room = pickRoom(location) ?? throw ctx.Skip($"Farmhouse has no rooms for {modelIdentifier}");
        var original = read(location, room) ?? "0";
        ctx.Defer(() => write(location, room, original));

        var id = model.UniqueIdentifierWithoutSeason;
        var decorationId = DecorationIdHelper.ToString(id);
        ctx.True(
            DataLoader.AdditionalWallpaperFlooring(Game1.content).Any(d => d.Id == decorationId),
            $"'{decorationId}' is registered in Data/AdditionalWallpaperFlooring"
        );

        var paintable = paintableFor(location, room);
        paintable.ApplyTexture(id);
        yield return Wait.Ticks(5);
        yield return Wait.Draws(3);

        ctx.Equal(id, paintable.TextureIdentifier, "Texture read back from the room");

        /// The game made a tile sheet out of our texture and placed tiles from its first cell
        var paths = AlternativeTextures.textureManager.GetAllTextures()
            .Where(t => t.UniqueIdentifierWithoutSeason == id)
            .Select(t => t.TexturePath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sheets = location.Map.TileSheets.Where(sheet => paths.Contains(sheet.ImageSource)).ToList();
        ctx.True(sheets.Count > 0, $"A tile sheet was created from {string.Join(" / ", paths)}");

        var usedTiles = location
            .Map.Layers.SelectMany(layer =>
                Enumerable.Range(0, layer.LayerWidth).SelectMany(x => Enumerable.Range(0, layer.LayerHeight).Select(y => layer.Tiles[x, y]))
            )
            .Where(tile => tile is not null && sheets.Contains(tile.TileSheet))
            .Select(tile => tile.TileIndex)
            .ToHashSet();

        ctx.Note($"Tiles used from our sheet: {string.Join(", ", usedTiles.OrderBy(i => i))}");
        ctx.True(usedTiles.Count > 0, "Some tiles in the room use our sheet");
        ctx.True(usedTiles.IsSubsetOf(expectedTiles), $"Only tiles {string.Join(", ", expectedTiles)} are used (canvas only has the first cell)");
    }
}
#endif
