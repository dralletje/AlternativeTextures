#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.InGameTests;
using AlternativeTexturesPaintTools.Tools;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Characters;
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
            new("Looks: cat takes a skin, and every breed", Cat),
            new("Looks: chicken takes a skin, and its normal look", Chicken),
            new("Looks: menu has No choice once something is chosen, which takes it back", NoChoice),
            new("Scissors: find the creature that's pointed at, also next to another", FindCreature),
            new("Tools: the removed ones can be thrown away", RemovedTools),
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

    static IEnumerable<Wait> Cat(TestContext ctx)
    {
        var cat = new Pet(0, 0, "1", "Cat");
        var thing = new WorldObject.Creature(cat);
        ctx.Equal(Look.OfGame("1"), thing.CurrentLook, "Look of a new cat");
        var breeds = cat.GetPetData().Breeds;
        TakesEachLook(ctx, thing, breeds.Count + 2);

        /// The pictures show the breed they're for, not the one the cat has
        var pictures = breeds.Select(breed => DrawnWith(thing, Look.OfGame(breed.Id))).ToList();
        ctx.Equal(breeds.Count, pictures.Distinct().Count(), "Different pictures");

        thing.Apply(Look.OfGame("2"));
        ctx.Equal("2", cat.whichBreed.Value, "The cat's breed");
        yield break;
    }

    static Microsoft.Xna.Framework.Graphics.Texture2D DrawnWith(WorldObject thing, Look look) =>
        ((Dral.Sprites.Sprite)UI.Preview.PreviewOn(thing.LookOptions.First(option => option.Look == look), thing)!)
            .Parts.Select(part => part.Drawable)
            .OfType<Dral.Sprites.TextureSprite>()
            .First()
            .Texture;

    static IEnumerable<Wait> Chicken(TestContext ctx)
    {
        TakesEachLook(ctx, new WorldObject.Creature(CreateAnimal("White Chicken")), 3);
        yield break;
    }

    static IEnumerable<Wait> NoChoice(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var chest = PlaceObject(ctx, "(BC)130");
        var thing = new WorldObject.Object(chest);
        ctx.Defer(() => Game1.activeClickableMenu = null);

        UI.GridMenu Open()
        {
            UI.LookMenu.Open(thing, "chest", "Paint Bucket");
            return (UI.GridMenu)Game1.activeClickableMenu;
        }
        ctx.False(Open().Items.OfType<UI.NoChoiceMenuItem>().Any(), "No choice is offered for a new chest");

        /// Another mod's choice isn't the player's
        Mod.Skins.SetSkin(chest, Mod.Skins.GetSkins(chest)[0].Id);
        ctx.False(Open().Items.OfType<UI.NoChoiceMenuItem>().Any(), "No choice is offered when only a mod chose");

        thing.Apply(Look.OfGame());
        var menu = Open();
        ctx.True(menu.Items.Last() is UI.NoChoiceMenuItem, "No choice is the last option");
        menu.ScrollTo(menu.Items.Count - 1);
        yield return Wait.Draws(60);
        ctx.True(menu.FrameOf(menu.Items.Last()) is not null, "No choice is drawn");
        var center = menu.FrameOf(menu.Items.Last())!.Value.Center;
        menu.receiveLeftClick(center.X, center.Y);
        yield return Wait.Draws(5);
        ctx.Equal(Mod.Skins.GetSkins(chest)[0].Id, Mod.Skins.GetSkin(chest), "The choice of the mod is back");
    }

    static IEnumerable<Wait> FindCreature(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var (chicken, horse) = (PlaceCreature(ctx, CreateAnimal("White Chicken")), PlaceCreature(ctx, new Horse(System.Guid.NewGuid(), 0, 0)));
        horse.Position = chicken.Position + new Vector2(Game1.tileSize, 0);
        var location = Game1.currentLocation;

        ctx.Equal<Character?>(chicken, ScissorsTool.CreatureAt(location, chicken.GetCursorPetBoundingBox().Center), "Pointing at the chicken");
        ctx.Equal<Character?>(horse, ScissorsTool.CreatureAt(location, horse.GetBoundingBox().Center), "Pointing at the horse");
        ctx.Null(ScissorsTool.CreatureAt(location, (chicken.Position + new Vector2(0, 5 * Game1.tileSize)).ToPoint()), "Pointing at neither");
    }

    static IEnumerable<Wait> RemovedTools(TestContext ctx)
    {
        foreach (var id in new[] { "SprayCan", "Catalogue" })
        {
            /// As they come out of a save
            var tool = new GenericTool { ItemId = $"PeacefulEnd.AlternativeTextures_{id}" };
            ctx.True(tool.canBeTrashed(), $"{id} can be thrown away");
            ctx.Null(ItemRegistry.GetData(tool.QualifiedItemId), $"Data of {id}");
        }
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
