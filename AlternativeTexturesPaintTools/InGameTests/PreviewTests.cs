#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTexturesPaintTools.UI;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Characters;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using AlternativeTextures.InGameTests;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTexturesPaintTools.InGameTests;

/// The pictures in the paint bucket menu. What they look like with the game's own textures is compared with the game in
/// Packages/Dral.Stardew.Tests; this is about packs' textures, with the mod's patches running.
static class PreviewTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("Preview: floor shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new Flooring("0"))),
            new("Preview: tree shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new Tree("1", 5))),
            new("Preview: tea bush shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateBush(Bush.greenTeaBush))),
            new("Preview: medium bush shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateBush(Bush.mediumBush))),
            new("Preview: fruit tree shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new FruitTree("633", 4), Season.Summer)),
            new("Preview: grass shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new Grass(Grass.springGrass, 4))),
            new("Preview: crop shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateCrop())),
            new("Preview: giant crop shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new GiantCrop("Melon", default))),
            new("Preview: stump shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new ResourceClump(ResourceClump.stumpIndex, 2, 2, default))),
            new("Preview: mine rock 1 shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new ResourceClump(ResourceClump.mineRock1Index, 2, 2, default))),
            new("Preview: mine rock 2 shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new ResourceClump(ResourceClump.mineRock2Index, 2, 2, default))),
            new("Preview: mine rock 3 shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new ResourceClump(ResourceClump.mineRock3Index, 2, 2, default))),
            new("Preview: mine rock 4 shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new ResourceClump(ResourceClump.mineRock4Index, 2, 2, default))),
            new("Preview: quarry boulder shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new ResourceClump(ResourceClump.quarryBoulderIndex, 2, 2, default, textureName: "TileSheets\\Objects_2"))),
            new("Preview: green rain bush 1 shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new ResourceClump(ResourceClump.greenRainBush1Index, 2, 2, default, textureName: "TileSheets\\Objects_2"))),
            new("Preview: green rain bush 2 shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new ResourceClump(ResourceClump.greenRainBush2Index, 2, 2, default, textureName: "TileSheets\\Objects_2"))),
            new("Preview: clump from another mod shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new ResourceClump(20, 2, 2, default, textureName: "TileSheets\\Objects_2"))),
            new("Preview: chest shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new Chest(true, "130"))),
            new("Preview: animated jar that's working shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new StardewValley.Object(default, "15") { showNextIndex = { Value = true } })),
            new("Preview: stone fence shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new Fence(default, "323", false))),
            new("Preview: auto-petter shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new StardewValley.Object(default, "272"))),
            new("Preview: artifact spot shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new StardewValley.Object("590", 1))),
            new("Preview: gate shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new Fence(default, "325", true))),
            new("Preview: chair shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, Furniture.GetFurnitureInstance("0"))),
            new("Preview: dresser shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateFurniture("Oak Dresser"))),
            new("Preview: bed shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateFurniture("Strawberry Double Bed"))),
            new("Preview: fish tank shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateFurniture("Modern Fish Tank"))),
            new("Preview: barn shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateBuilding("Barn"))),
            new("Preview: deluxe barn shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateBuilding("Deluxe Barn"))),
            new("Preview: junimo hut shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateBuilding("Junimo Hut"))),
            new("Preview: fish pond shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateBuilding("Fish Pond"))),
            new("Preview: shipping bin shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateBuilding("Shipping Bin"))),
            new("Preview: stable shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateBuilding("Stable"))),
            new("Preview: calf shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, () => CreateAnimal("Brown Cow"))),
            new("Preview: cat shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, () => new Pet(0, 0, "0", "Cat"))),
            new("Preview: horse shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, () => new Horse(Guid.NewGuid(), 0, 0))),
            new("Preview: mailbox shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, (_, _) => new WorldObject.Mailbox(Game1.getFarm()))),
        ];

    static Bush CreateBush(int size)
    {
        var bush = new Bush();
        bush.size.Value = size;
        return bush;
    }

    /// Poppy
    static HoeDirt CreateCrop() => new(0, Game1.getFarm()) { crop = new Crop("453", 1, 1, Game1.getFarm()) };

    static Furniture CreateFurniture(string name) =>
        Furniture.GetFurnitureInstance(DataLoader.Furniture(Game1.content).First(x => x.Value.StartsWith($"{name}/")).Key);

    static Building CreateBuilding(string type)
    {
        var building = Building.CreateInstanceFromId(type, default);
        building.daysOfConstructionLeft.Value = 0;
        building.load();
        return building;
    }

    static IEnumerable<Wait> Preview(TestContext ctx, TerrainFeature feature, Season? season = null) =>
        Preview(
            ctx,
            (location, tile) =>
            {
                if (feature is ResourceClump clump)
                {
                    clump.Tile = tile;
                    location.resourceClumps.Add(clump);
                    ctx.Defer(() => location.resourceClumps.Remove(clump));
                }
                else
                {
                    location.terrainFeatures.Add(tile, feature);
                    ctx.Defer(() => location.terrainFeatures.Remove(tile));
                }
                return new WorldObject.TerrainFeature(feature);
            },
            season
        );

    static IEnumerable<Wait> Preview(TestContext ctx, StardewValley.Object placed) =>
        Preview(
            ctx,
            (location, tile) =>
            {
                placed.Location = location;
                placed.TileLocation = tile;
                if (placed is Furniture furniture)
                {
                    location.furniture.Add(furniture);
                    ctx.Defer(() => location.furniture.Remove(furniture));
                }
                else
                {
                    location.objects.Add(tile, placed);
                    ctx.Defer(() => location.objects.Remove(tile));
                }
                return new WorldObject.Object(placed);
            }
        );

    static IEnumerable<Wait> Preview(TestContext ctx, Func<Character> create) =>
        Preview(ctx, (_, _) => new WorldObject.Creature(PlaceCreature(ctx, create())));

    static IEnumerable<Wait> Preview(TestContext ctx, Building building) =>
        Preview(
            ctx,
            (location, tile) =>
            {
                building.tileX.Value = (int)tile.X;
                building.tileY.Value = (int)tile.Y;
                location.buildings.Add(building);
                ctx.Defer(() => location.buildings.Remove(building));
                return new WorldObject.Building(building);
            }
        );

    static IEnumerable<Wait> Preview(TestContext ctx, Func<GameLocation, Vector2, WorldObject> place, Season? season = null)
    {
        /// For what the example pack only has in one season
        if (season is { } inSeason)
            SetOption(ctx, () => Game1.season, value => Game1.season = value, inSeason);

        foreach (var wait in WarpToFarm())
            yield return wait;

        var location = Game1.currentLocation;
        var tile = FindFreeTile(ctx, location, Game1.player.Tile);
        var worldObject = place(location, tile);
        var options = worldObject.LookOptions.ToList();
        var skin = options.FirstOrDefault(option => option.Skin?.PackId is ExamplePackId or SwatchPackId) ?? throw ctx.Skip($"The example packs have nothing for it in {Game1.season}");
        ctx.NotNull(skin.Skin?.GetTexture(Game1.season), "Texture of the skin");

        void Check(string when)
        {
            var texture = ctx.NotNull(skin.Skin?.GetCurrentTexture(worldObject, Game1.season), "Texture of the skin now");
            ctx.True(TexturesIn(skin, worldObject).Contains(texture), $"Preview of the pack's texture uses it, {when}");

            var normal = TexturesIn(options[0], worldObject);
            ctx.True(normal.Count > 0, $"Default has a preview, {when}");
            ctx.False(normal.Contains(texture), $"Default doesn't show the pack's texture, {when}");
            ctx.True(normal.All(x => !x.Name.Contains(skin.Skin!.PackId)), $"Default only uses the game's textures, {when}");
        }

        Check("before painting");
        var original = worldObject.CurrentLook;
        worldObject.Apply(skin.Look);
        ctx.Defer(() => worldObject.Apply(original));
        ctx.Equal(skin.Look, worldObject.CurrentLook, "Look after painting");
        yield return Wait.Draws(5);
        Check("after painting");
    }

    static List<Texture2D> TexturesIn(LookOption option, WorldObject worldObject) =>
        option.PreviewOn(worldObject) is Sprite sprite
            ? [.. sprite.Parts.Select(part => part.Drawable).OfType<TextureSprite>().Select(part => part.Texture)]
            : [];
}
#endif
