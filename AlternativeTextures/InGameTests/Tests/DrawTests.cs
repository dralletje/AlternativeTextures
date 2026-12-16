#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;
using static AlternativeTextures.InGameTests.TestHelpers;
using Object = StardewValley.Object;

namespace AlternativeTextures.InGameTests.Tests;

/// Which sprites things with a skin are drawn with. The game draws them itself, see SpriteSwap.
static class DrawTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("Drawing: chest with a color uses the layers that its skin has for that, also next to the color picker", ColoredChests),
            new("Drawing: chest with a color looks like its skin when that has no layers for it", ChestWithoutLayers),
            new("Drawing: sprinkler keeps what's on it, and an item on a table has its own skin", OtherSprites),
            new("Drawing: taller art stands in the same place", TallArt),
            new("Drawing: first sprite is used when the skin doesn't have the one the game wants", MissingSprites),
            new("Drawing: gate that's about to break still looks like a gate", BrokenGate),
            new("Drawing: crab pot has its own skin, and what it caught hasn't", CrabPotWithCatch),
            new("Drawing: stable that was just built rises like the game's", NewStable),
            new("Drawing: lid of the shipping bin follows its skin, and is normal again without", ShippingBinLid),
            new("Drawing: animation goes before the game's own sprites of a working machine", AnimatedMachine),
        ];

    static IEnumerable<Wait> ColoredChests(TestContext ctx)
    {
        RequirePack(ctx);
        foreach (var wait in WarpToFarm())
            yield return wait;

        /// The second one has its layers in one file with those of the other variation
        foreach (var (id, variation) in new[] { ("130", 0), ("BigStoneChest", 1) })
        {
            var chest = PlaceChest(ctx, id);
            GiveSwatch(chest, variation);
            ctx.Equal("Colored: no, 0,0 | Colored: no, 16,0", Describe(Draw(chest)), $"Chest {id} without a color");

            chest.playerChoiceColor.Value = Color.Red;
            var drawn = Draw(chest);
            /// In the order of the game: body, band below, over the lid, lid
            ctx.Equal("Colored: yes, 0,0 | Colored: yes, 0,53 | Colored: yes, 16,32 | Colored: yes, 16,0", Describe(drawn), $"Chest {id} with a color");
            ctx.Equal("red white white red", string.Join(" ", drawn.Select(x => x.Color == Color.Red ? "red" : x.Color == Color.White ? "white" : $"{x.Color}")), $"Colors of chest {id}");
        }

        var opened = PlaceChest(ctx, "130");
        GiveSwatch(opened, 0);
        opened.playerChoiceColor.Value = Color.Red;
        opened.ShowMenu();
        ctx.Defer(() => Game1.activeClickableMenu = null);
        var picker = ctx.NotNull((Game1.activeClickableMenu as ItemGrabMenu)?.chestColorPicker, "Color picker");
        var preview = (Chest)picker.itemToDrawColored;
        var shown = DrawRecorder.Record(batch => preview.draw(batch, 0, 0, 1f, local: true));
        ctx.Equal(4, shown.Count(x => IsColored(x)), "Sprites of the layers next to the color picker");
        preview.playerChoiceColor.Value = Color.Black;
        ctx.Equal("Colored: no, 0,0", Describe(DrawRecorder.Record(batch => preview.draw(batch, 0, 0, 1f, local: true))), "With no color chosen");
    }

    static IEnumerable<Wait> ChestWithoutLayers(TestContext ctx)
    {
        RequirePack(ctx);
        foreach (var wait in WarpToFarm())
            yield return wait;

        var chest = PlaceChest(ctx, "130");
        GiveSwatch(chest, 1);
        chest.playerChoiceColor.Value = Color.Red;
        var drawn = Draw(chest);
        ctx.Equal("Colored: no, 0,0 | Colored: no, 16,0", Describe(drawn), "Sprites");
        ctx.True(drawn.All(x => x.Color == Color.White), "They don't have the color");
    }

    static IEnumerable<Wait> OtherSprites(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        var sprinkler = PlaceObject(ctx, "(O)621");
        sprinkler.heldObject.Value = ItemRegistry.Create<Object>("(O)915");
        var skin = GiveBlank(sprinkler, 16, 16, 16, 16);
        var drawn = Draw(sprinkler);
        ctx.Equal(1, drawn.Count(x => x.Texture == skin.Texture), "Sprites of the skin");
        ctx.Equal(1, drawn.Count(x => x.Texture == Game1.objectSpriteSheet), "Sprites of what's on it");

        var table = Furniture.GetFurnitureInstance(Game1.content.Load<Dictionary<string, string>>("Data\\Furniture").First(pair => pair.Value.StartsWith("Oak Table/")).Key);
        table.heldObject.Value = sprinkler;
        ctx.Equal(1, Draw(table).Count(x => x.Texture == skin.Texture), "Sprites of the skin on a table");
    }

    static IEnumerable<Wait> TallArt(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        var lantern = PlaceObject(ctx, "(O)746");
        static float Bottom(DrawnSprite sprite) => sprite.Position.Y + ((sprite.Source.Height - sprite.Origin.Y) * sprite.Scale.Y);
        var normal = Draw(lantern)[^1];
        var skin = GiveBlank(lantern, 16, 32, 16, 32);
        var tall = Draw(lantern)[^1];
        ctx.Equal(skin.Texture, tall.Texture, "Texture");
        ctx.Equal(32, tall.Source.Height, "Height of the sprite");
        ctx.Equal(Bottom(normal), Bottom(tall), "Where it stands");
        ctx.Equal(normal.Position.X, tall.Position.X, "Where it is");
    }

    static IEnumerable<Wait> MissingSprites(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        var mannequin = (Mannequin)PlaceObject(ctx, "(M)MannequinMale");
        mannequin.facing.Value = 2;
        var first = GiveBlank(mannequin, 16, 32, 16, 32);
        ctx.Equal(new Rectangle(0, 0, 16, 32), Draw(mannequin).Single(x => x.Texture == first.Texture).Source, "Mannequin with one sprite");
        var all = GiveBlank(mannequin, 16, 32, 64, 32);
        ctx.Equal(new Rectangle(32, 0, 16, 32), Draw(mannequin).Single(x => x.Texture == all.Texture).Source, "Mannequin with one for every direction");

        var kit = new Torch("278", true) { IsOn = true };
        Place(ctx, kit);
        var back = GiveBlank(kit, 16, 32, 16, 32);
        ctx.Equal(1, Draw(kit).Count(x => x.Texture == back.Texture), "Sprites of a cookout kit without a front");
        var both = GiveBlank(kit, 16, 32, 32, 32);
        ctx.Equal(2, Draw(kit).Count(x => x.Texture == both.Texture), "Sprites of a cookout kit with a front");
    }

    static IEnumerable<Wait> BrokenGate(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        var gate = new Fence(Vector2.Zero, "325", true);
        Place(ctx, gate);
        var skin = GiveBlank(gate, 48, 224, 48, 224);
        ctx.Equal(new Rectangle(32, 32, 16, 32), Draw(gate).Single(x => x.Texture == skin.Texture).Source, "Gate");
        gate.health.Value = 0.5f;
        ctx.Equal(new Rectangle(32, 32, 16, 32), Draw(gate).Single(x => x.Texture == skin.Texture).Source, "Gate that's about to break");
    }

    static IEnumerable<Wait> CrabPotWithCatch(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        var pot = new CrabPot();
        Place(ctx, pot);
        var skin = GiveBlank(pot, 16, 16, 80, 16);
        ctx.Equal(new Rectangle(0, 0, 16, 16), Draw(pot).Single().Source, "Empty one on land, so without water over it");
        pot.heldObject.Value = ItemRegistry.Create<Object>("(O)715");
        pot.readyForHarvest.Value = true;
        var drawn = Draw(pot);
        ctx.Equal(new Rectangle(64, 0, 16, 16), drawn.Single(x => x.Texture == skin.Texture).Source, "With a catch");
        ctx.Equal(1, drawn.Count(x => x.Texture == Game1.objectSpriteSheet), "Sprites of the catch");
    }

    static IEnumerable<Wait> NewStable(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        var stable = FarmBuilding(ctx, "Stable");
        var timer = (Netcode.NetInt)HarmonyLib.AccessTools.Field(typeof(StardewValley.Buildings.Building), "newConstructionTimer").GetValue(stable)!;
        ctx.Defer(() => timer.Value = 0);
        List<DrawnSprite> DrawNew()
        {
            stable.resetTexture();
            timer.Value = 500;
            return DrawRecorder.Record(stable.draw).Where(x => x.Texture == stable.texture.Value).ToList();
        }

        var normal = DrawNew();
        GiveBlank(stable, 64, 96, 64, 96);
        var skinned = DrawNew();
        ctx.NotEqual(normal[0].Texture, skinned[0].Texture, "Texture");
        ctx.Equal(string.Join(" | ", normal.Select(x => $"{x.Source} at {x.Position}")), string.Join(" | ", skinned.Select(x => $"{x.Source} at {x.Position}")), "Sprites");
    }

    static IEnumerable<Wait> ShippingBinLid(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        var bin = FarmBuilding(ctx, "Shipping Bin");
        DrawnSprite Lid() => DrawRecorder.Record(bin.draw)[^1];
        yield return Wait.Ticks(2);
        var normal = Lid();
        var skin = GiveBlank(bin, 32, 32, 64, 32);
        bin.resetTexture();
        yield return Wait.Ticks(2);
        ctx.Equal(skin.Texture, Lid().Texture, "Texture of the lid");
        ctx.Equal(normal.Position, Lid().Position, "Where the lid is");
        IPaintable.From(bin).ApplyTexture(null);
        bin.resetTexture();
        yield return Wait.Ticks(2);
        ctx.Equal(normal.Texture, Lid().Texture, "Texture of the lid without a skin");
        ctx.Equal(normal.Source, Lid().Source, "Sprite of the lid without a skin");
    }

    static IEnumerable<Wait> AnimatedMachine(TestContext ctx)
    {
        RequirePack(ctx);
        foreach (var wait in WarpToFarm())
            yield return wait;

        var jar = PlaceObject(ctx, "(BC)15");
        GiveSwatch(jar, 0);
        jar.MinutesUntilReady = 100;
        jar.showNextIndex.Value = true;
        for (var i = 0; i < 10; i++)
        {
            var sprite = Draw(jar)[0];
            ctx.True(sprite.Texture.Name.Contains("Preserves Jar"), $"The skin is drawn, got {sprite.Texture.Name}");
            ctx.Equal(sprite.Texture.Bounds, sprite.Source, "Part of the frame");
            yield return Wait.Ticks(10);
        }
    }

    ///////////////////////////////////////////////////////////////

    static bool IsColored(DrawnSprite sprite) => sprite.Texture.Name.EndsWith("_Colored");

    static string Describe(IEnumerable<DrawnSprite> sprites) =>
        string.Join(" | ", sprites.Select(x => $"Colored: {(IsColored(x) ? "yes" : x.Texture.Name.Contains(SwatchPackId) ? "no" : x.Texture.Name)}, {x.Source.X},{x.Source.Y}"));

    static List<DrawnSprite> Draw(Object thing) => DrawRecorder.Record(batch => thing.draw(batch, (int)thing.TileLocation.X, (int)thing.TileLocation.Y, 1f));

    static void GiveSwatch(Object thing, int variation)
    {
        var paintable = IPaintable.From(thing);
        paintable.ApplyTexture(new(SwatchPackId, paintable.ModelIdentifier, variation));
    }

    static int blanks = 5000;

    /// A skin that isn't in any pack
    static AlternativeTextureModel GiveBlank(WorldObject thing, int width, int height, int imageWidth, int imageHeight)
    {
        var paintable = IPaintable.From(thing);
        var skin = new AlternativeTextureModel
        {
            ForModel = paintable.ModelIdentifier,
            Season = Game1.currentLocation.GetSeason(),
            PackManifest = AlternativeTextures.textureManager.GetAllTextures().First().PackManifest,
            Variation = blanks++,
            DisplayName = null,
            TextureWidth = width,
            TextureHeight = height,
            TextureRaw = new() { Width = imageWidth, Height = imageHeight, Bytes = new byte[imageWidth * imageHeight * 4] },
        };
        AlternativeTextures.textureManager.AddAlternativeTexture(skin);
        paintable.ApplyTexture(skin.UniqueIdentifierWithoutSeason);
        return skin;
    }

    static Chest PlaceChest(TestContext ctx, string id)
    {
        var chest = new Chest(true, id);
        Place(ctx, chest);
        chest.resetLidFrame();
        return chest;
    }

    static void Place(TestContext ctx, Object thing)
    {
        var location = Game1.currentLocation;
        var tile = FindFreeTile(ctx, location, Game1.player.Tile);
        thing.TileLocation = tile;
        thing.Location = location;
        location.objects.Add(tile, thing);
        ctx.Defer(() => location.objects.Remove(tile));
    }
}
#endif
