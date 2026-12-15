#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.InGameTests;
using AlternativeTexturesPaintTools.Tools;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Objects;
using StardewValley.Tools;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTexturesPaintTools.InGameTests;

/// Choosing looks, without the menu
static class LookTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("Looks: cabin takes a skin, the game's own skins, and its normal look", Cabin),
            new("Looks: wallpaper and floor take a skin, and the game's own by number", Room),
            new("Looks: mailbox offers its normal look", Mailbox),
            new("Brush: copies a look and paints it on the same kind of thing only", CopyAndPaint),
            new("Brush: copies the game's own skin of a building", CopyGameLook),
            new("Brush: filled by an older version still works", OldBrush),
        ];

    static void TakesEachLook(TestContext ctx, WorldObject thing, int atLeast)
    {
        var options = thing.LookOptions.ToList();
        ctx.True(options.Count >= atLeast, $"{thing} has options (got {options.Count})");
        ctx.Equal(options.Count, options.Select(option => option.Look).Distinct().Count(), "Different options");
        foreach (var option in options)
        {
            thing.Apply(option.Look);
            ctx.Equal(option.Look, thing.CurrentLook, $"Look of {thing} after choosing {option.Name}");
        }
    }

    static IEnumerable<Wait> Cabin(TestContext ctx)
    {
        RequirePack(ctx);
        var cabin = FarmBuilding(ctx, "Cabin");
        var thing = new WorldObject.Building(cabin);
        ctx.True(thing.LookOptions.Any(option => option.Look.GameLook == "Log Cabin"), "Offers the log cabin");
        ctx.True(thing.LookOptions.Any(option => option.Skin is not null), "Offers skins from packs");
        TakesEachLook(ctx, thing, 4);

        thing.Apply(Look.OfGame("Log Cabin"));
        ctx.Equal("Log Cabin", cabin.skinId.Value, "The game's skin of the cabin");
        thing.Apply(Look.OfGame());
        ctx.Null(cabin.skinId.Value, "The game's skin of the normal cabin");
        yield break;
    }

    static IEnumerable<Wait> Room(TestContext ctx)
    {
        var home = Utility.getHomeOfFarmer(Game1.player);
        var wallpaper = home.appliedWallpaper.Keys.First();
        var floor = home.appliedFloor.Keys.First();
        var (originalWallpaper, originalFloor) = (home.appliedWallpaper[wallpaper], home.appliedFloor[floor]);
        ctx.Defer(() =>
        {
            home.SetWallpaper(originalWallpaper, wallpaper);
            home.SetFloor(originalFloor, floor);
        });

        TakesEachLook(ctx, new WorldObject.Wallpaper(home, wallpaper), 100);
        TakesEachLook(ctx, new WorldObject.Floor(home, floor), 40);
        new WorldObject.Wallpaper(home, wallpaper).Apply(Look.OfGame("7"));
        ctx.Equal("7", home.appliedWallpaper[wallpaper], "The game's wallpaper number 7");
        yield break;
    }

    static IEnumerable<Wait> Mailbox(TestContext ctx)
    {
        var mailbox = new WorldObject.Mailbox(Game1.getFarm());
        var original = mailbox.CurrentLook;
        ctx.Defer(() => mailbox.Apply(original));
        ctx.True(mailbox.LookOptions.First().Look.IsOfGame, "The first option is the normal look");
        TakesEachLook(ctx, mailbox, 2);
        yield break;
    }

    static PaintBrushFilledTool Copy(TestContext ctx, WorldObject thing, Vector2 tile)
    {
        var brush = ctx.NotNull(PaintBrushFilledTool.CopyFrom(new WorldTile(Game1.currentLocation, tile)), $"A brush with the look of {thing}");
        return new PaintBrushFilledTool(ctx.Helper, (GenericTool)brush);
    }

    static IEnumerable<Wait> CopyAndPaint(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var (from, to, furnace) = (PlaceObject(ctx, "(BC)130"), PlaceObject(ctx, "(BC)130"), PlaceObject(ctx, "(BC)13"));
        var look = new WorldObject.Object(from).LookOptions.First(option => option.Skin?.PackId == ExamplePackId).Look;
        new WorldObject.Object(from).Apply(look);

        var brush = Copy(ctx, new WorldObject.Object(from), from.TileLocation);
        brush.PaintOn(new WorldTile(Game1.currentLocation, to.TileLocation));
        brush.PaintOn(new WorldTile(Game1.currentLocation, furnace.TileLocation));
        ctx.Equal(look, new WorldObject.Object(to).CurrentLook, "Look of the other chest");
        ctx.Null(Mod.Skins.GetSkin(furnace), "Skin of the furnace");

        /// With the brush in hand, its outline and picture get drawn
        using var _ = brush.Start();
        yield return Wait.Draws(5);
    }

    static IEnumerable<Wait> CopyGameLook(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var cabin = FarmBuilding(ctx, "Cabin");
        var thing = new WorldObject.Building(cabin);
        thing.Apply(Look.OfGame("Log Cabin"));
        var tile = new Vector2(cabin.tileX.Value, cabin.tileY.Value);
        var brush = Copy(ctx, thing, tile);
        thing.Apply(Look.OfGame());
        brush.PaintOn(new WorldTile(Game1.currentLocation, tile));
        ctx.Equal("Log Cabin", cabin.skinId.Value, "The game's skin after painting");
    }

    static IEnumerable<Wait> OldBrush(TestContext ctx)
    {
        Look Read(string kind, string owner, int variation)
        {
            var brush = ItemRegistry.Create(ToolIds.PAINT_BRUSH_FILLED_ID);
            brush.modData[PaintBrushFilledTool.KindKey] = kind;
            brush.modData[PaintBrushFilledTool.OldTextureKey] =
                $$"""{"Owner":"{{owner}}","ForModel":{"Type":1,"IsName":true,"String":"-"},"Variation":{{variation}}}""";
            return PaintBrushFilledTool.LookIn(brush);
        }

        var chest = new WorldObject.Object(new Chest(true, "130"));
        var expected = chest.LookOptions.First(option => option.Skin?.PackId == ExamplePackId).Look;
        ctx.Equal(expected, Read("Craftable_Chest", ExamplePackId, 0), "A pack's skin");
        ctx.Equal(Look.OfGame(), Read("Craftable_Chest", "Stardew.Default", -1), "The normal look");
        ctx.Equal(Look.OfGame("7"), Read("Decoration_Wallpaper", "Stardew.Default", 7), "The game's wallpaper");
        ctx.Equal(Look.OfGame("Log Cabin"), Read("Building_Cabin", "Log Cabin", -1), "The game's skin of a building");
        yield break;
    }
}
#endif
