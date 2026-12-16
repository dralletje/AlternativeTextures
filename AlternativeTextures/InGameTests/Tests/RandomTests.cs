#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Monsters;
using StardewValley.TerrainFeatures;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTextures.InGameTests.Tests;

/// Of the AlternativeTexturesRandom mod, with its default config. Only with EXTRA_MODS=AlternativeTexturesRandom (see
/// InGameContainer/README.md), and then only these: it gives skins to what the other tests make.
static class RandomTests
{
    public const string ModId = "dralletje.AlternativeTexturesRandom";

    public static IEnumerable<InGameTest> Get() =>
        [
            new("Random: new trees, crops, animals, monsters and artifact spots get a skin", NewThings),
            new("Random: large rocks in the mines get a skin", MineRocks),
            new("Random: placed objects stay normal", OffByDefault),
            new("Random: an object that's placed again doesn't get another skin", PlacedAgain),
            new("Random: what the player chose, also Default, stays", AlreadyChosen),
            new("Random: what was there when the save was loaded stays normal", WasThere),
            new("Random: next crop on the same dirt gets its own skin", NextCrop),
        ];

    /// More than it needs between two looks
    static readonly Wait ALook = Wait.Ticks(15);

    /// A different one each time, also when nothing is there yet
    static Vector2 NextTile(TestContext ctx) => FindFreeTile(ctx, Game1.currentLocation, Game1.player.Tile + new Vector2(0, 3));

    static T Plant<T>(TestContext ctx, T feature)
        where T : TerrainFeature
    {
        var location = Game1.currentLocation;
        var tile = NextTile(ctx);
        location.terrainFeatures.Add(tile, feature);
        ctx.Defer(() => location.terrainFeatures.Remove(tile));
        return feature;
    }

    static IEnumerable<Wait> Start(TestContext ctx)
    {
        /// What comes out is random: the same every time here
        SetOption(ctx, () => Game1.random, value => Game1.random = value, new Random(1));
        return WarpToFarm();
    }

    static IEnumerable<Wait> NewThings(TestContext ctx)
    {
        foreach (var wait in Start(ctx))
            yield return wait;
        var location = Game1.currentLocation;

        var slime = new GreenSlime(NextTile(ctx) * 64f) { DamageToFarmer = 0 };
        location.characters.Add(slime);
        ctx.Defer(() => location.characters.Remove(slime));
        var chicken = new FarmAnimal("White Chicken", Game1.Multiplayer.getNewID(), Game1.player.UniqueMultiplayerID);
        chicken.Position = NextTile(ctx) * 64f;
        location.animals.Add(chicken.myID.Value, chicken);
        ctx.Defer(() => location.animals.Remove(chicken.myID.Value));

        var trees = Enumerable.Range(0, 12).Select(_ => Plant(ctx, new Tree("1", 5))).ToList();
        WorldObject[] things =
        [
            .. trees,
            slime,
            chicken,
            PlaceObject(ctx, "(O)590"),
            Plant(ctx, new HoeDirt(0, location) { crop = new Crop("453", 1, 1, location) }),
            Plant(ctx, new Grass(Grass.springGrass, 4)),
        ];
        yield return ALook;

        var api = ApiTests.Api(ctx);
        foreach (var thing in things)
        {
            ctx.True(api.GetSkins(thing).Any(skin => skin.Seasons.Contains(Game1.season)), $"{thing.GetType().Name} has skins to pick from");
            ctx.NotNull(api.GetSkin(thing), $"Skin of the {thing.GetType().Name}");
        }
        var looks = trees.Select(tree => api.GetSkin(tree)!).Distinct().OrderBy(look => look).ToList();
        ctx.Note($"Trees got {string.Join(", ", looks)}");
        ctx.True(looks.Contains("Default"), "Some trees look normal");
        ctx.True(looks.Count > 1, "Some trees don't");
    }

    static IEnumerable<Wait> MineRocks(TestContext ctx)
    {
        foreach (var wait in Start(ctx))
            yield return wait;
        var api = ApiTests.Api(ctx);
        /// Not every level has them. The same ones each time: it depends on the save and the day. No elevator levels.
        var level = Enumerable.Range(1, 39).Where(level => level % 5 != 0).FirstOrDefault(level => MineShaft.GetMine($"UndergroundMine{level}").resourceClumps.Count > 1);
        ctx.True(level > 0, "There's a level with large rocks");
        ctx.Note($"Level {level}");

        Game1.enterMine(level);
        yield return Wait.Until(() => Game1.currentLocation is MineShaft mine && mine.mineLevel == level && StardewModdingAPI.Context.IsPlayerFree, "the player to be in the mines");
        yield return ALook;
        var rocks = Game1.currentLocation.resourceClumps.ToList();
        ctx.True(rocks.Count > 1, "There are large rocks");
        foreach (var rock in rocks)
            ctx.NotNull(api.GetSkin(rock), $"Skin of {api.GetKind(rock)}");
        ctx.Note($"Rocks got {string.Join(", ", rocks.Select(rock => api.GetSkin(rock)))}");

        /// To see one in the recording
        var painted = rocks.FirstOrDefault(rock => api.GetSkin(rock) != "Default") ?? rocks[0];
        Game1.player.setTileLocation(painted.Tile + new Vector2(0, 2));
        yield return Wait.Draws(60);
        foreach (var wait in WarpToFarm())
            yield return wait;
    }

    static IEnumerable<Wait> OffByDefault(TestContext ctx)
    {
        foreach (var wait in Start(ctx))
            yield return wait;
        var chest = PlaceObject(ctx, "(BC)130");
        yield return ALook;
        ctx.Null(ApiTests.Api(ctx).GetSkin(chest), "Skin of a new chest");
    }

    static IEnumerable<Wait> PlacedAgain(TestContext ctx)
    {
        foreach (var wait in Start(ctx))
            yield return wait;
        var api = ApiTests.Api(ctx);
        var location = Game1.currentLocation;
        /// The only object that's on by default. Enough that they can't all get the same again by chance.
        var spots = Enumerable.Range(0, 8).Select(_ => PlaceObject(ctx, "(O)590")).ToList();
        yield return ALook;
        var skins = spots.Select(spot => ctx.NotNull(api.GetSkin(spot), "Skin of an artifact spot")).ToList();
        foreach (var spot in spots)
        {
            var again = (StardewValley.Object)spot.getOne();
            again.TileLocation = spot.TileLocation;
            location.objects[spot.TileLocation] = again;
        }
        yield return ALook;
        ctx.Equal(string.Join(", ", skins), string.Join(", ", spots.Select(spot => api.GetSkin(location.objects[spot.TileLocation]))), "Skins after placing them again");
    }

    static IEnumerable<Wait> AlreadyChosen(TestContext ctx)
    {
        foreach (var wait in Start(ctx))
            yield return wait;
        var api = ApiTests.Api(ctx);
        /// Enough that they can't all get the same one by chance
        var normal = Enumerable.Range(0, 6).Select(_ => new Tree("1", 5)).ToList();
        var painted = Enumerable.Range(0, 6).Select(_ => new Tree("1", 5)).ToList();
        var skin = api.GetSkins(painted[0])[0].Id;
        foreach (var tree in normal)
            api.SetSkin(Plant(ctx, tree), "Default", OtherModsCopyOfPriority.Player);
        foreach (var tree in painted)
            api.SetSkin(Plant(ctx, tree), skin, OtherModsCopyOfPriority.Player);
        yield return ALook;
        ctx.True(normal.All(tree => api.GetSkin(tree) == "Default"), "Trees with Default keep it");
        ctx.True(painted.All(tree => api.GetSkin(tree) == skin), "Painted trees keep their skin");
    }

    static IEnumerable<Wait> WasThere(TestContext ctx)
    {
        foreach (var wait in Start(ctx))
            yield return wait;
        yield return ALook;
        var api = ApiTests.Api(ctx);
        var trees = Game1.getFarm().terrainFeatures.Values.OfType<Tree>().Where(tree => api.GetSkins(tree).Count > 0).ToList();
        ctx.True(trees.Count > 10, $"The farm has trees with skins to pick from (got {trees.Count})");
        ctx.Equal(0, trees.Count(tree => api.GetSkin(tree) is not null), "Trees of the save that got a skin");
    }

    static IEnumerable<Wait> NextCrop(TestContext ctx)
    {
        foreach (var wait in Start(ctx))
            yield return wait;
        var location = Game1.currentLocation;
        var api = ApiTests.Api(ctx);
        /// The parsnip has no skins, so this dirt only gets one once there's a poppy on it
        var dirt = Plant(ctx, new HoeDirt(0, location) { crop = new Crop("472", 1, 1, location) });
        yield return ALook;
        ctx.Null(api.GetSkin(dirt), "Skin of the parsnip");
        dirt.crop = new Crop("453", 1, 1, location);
        yield return ALook;
        ctx.NotNull(api.GetSkin(dirt), "Skin of the poppy");
    }
}
#endif
