#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SkiaSharp;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using static AlternativeTextures.InGameTests.TestHelpers;
using Object = StardewValley.Object;

namespace AlternativeTextures.InGameTests.Tests;

/// Skins that move. What old packs have is in the example pack, the rest in `[AT] Test Swatches`: there, every frame has
/// its own color and its number on it, so a recording of the run shows them.
static class AnimationTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("Animation: frames are cut where old packs have them", OldLayouts),
            new("Animation: a cask has other frames while it works", Machine),
            new("Animation: an old pack's chest, sconce, tree and auto-petter show all their frames", OldPacks),
            new("Animation: things next to each other don't move at once, but do with AnimateInSync", Offsets),
            new("Animation: path, tree and goat show all their frames", NewKinds),
            new("Animation: building keeps its paint in every frame", PaintedBuilding),
            new("Animation: nothing is saved, and textures are only made once", NothingSaved),
        ];

    static void Give(WorldObject thing, string packId) =>
        _ = new AlternativeTexturesApi("test").GetSkins(thing).FirstOrDefault(skin => skin.PackId == packId && skin.IsAnimated) is { } skin
            && new AlternativeTexturesApi(AlternativeTextures.MOD_ID).SetSkin(thing, skin.Id)
                ? true
                : throw new TestFailedException($"{packId} has no animated skin for {thing}");

    static IEnumerable<Wait> OldLayouts(TestContext ctx)
    {
        var pack = ExamplePack(ctx);

        void Check(string image, AlternativeTextureModel? skin, int frame, object thing, SKRectI expected)
        {
            ctx.NotNull(skin?.Animation, $"Animation of {image}");
            using var png = LoadPng(Path.Combine(pack.DirectoryPath, "Textures", image));
            var texture = skin!.GetFrame(skin.AreaOf(frame, thing));
            ctx.True(texture.Width >= expected.Width && texture.Height == expected.Height, $"Size of frame {frame} of {image}: {texture.Bounds}");
            ctx.Null(ComparePixels(png, expected, PixelsOf(texture)), $"Difference in frame {frame} of {image}");
        }

        AlternativeTextureModel? Craftable(string name, int variation) => ExampleTexture(TextureType.Craftable.WithName(name), variation);

        Check("Craftables/AnimatedCask/texture.png", Craftable("Cask", 0), 3, new Cask(default), new(48, 0, 64, 32));
        /// The body and the lid that opens, again for every frame
        Check("Craftables/Chest/texture_1.png", Craftable("Chest", 1), 2, new Chest(true, "130"), new(192, 0, 288, 32));
        /// The body is the second sprite of a frame, and starts at 48 in the next one
        Check("Texture Exceptions/AutoPetterAnimated/texture.png", Craftable("Auto-Petter", 0), 1, new Object(default, "272"), new(32, 0, 80, 32));
        var sconce = CreateFurniture("Wall Sconce");
        Check("Furniture/WallScone/texture.png", ExampleTexture(TextureType.Furniture.WithName("Wall Sconce"), 0), 2, sconce, new(32, 0, 48, 32));
        yield break;
    }

    static IEnumerable<Wait> Machine(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var cask = new Cask(default);
        Place(ctx, cask);
        Give(cask, ExamplePackId);

        HashSet<int> idle = [];
        HashSet<int> working = [];
        for (var i = 0; i < 40; i++)
        {
            cask.MinutesUntilReady = 0;
            idle.Add(FrameOf(cask));
            cask.MinutesUntilReady = 100;
            working.Add(FrameOf(cask));
            yield return Wait.Ticks(5);
        }
        ctx.Equal("0 4 5", string.Join(" ", idle.OrderBy(x => x)), "Frames when it does nothing");
        ctx.Equal("0 1 2 3", string.Join(" ", working.OrderBy(x => x)), "Frames when it works");
    }

    static IEnumerable<Wait> OldPacks(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;

        var chest = new Chest(true, "130");
        var petter = new Object(default, "272");
        Place(ctx, chest);
        Place(ctx, petter);
        var sconce = CreateFurniture("Wall Sconce");
        var tree = CreateFurniture("Tree of the Winter Star");
        Place(ctx, sconce);
        Place(ctx, tree);
        foreach (var thing in (Object[])[chest, petter, sconce, tree])
            Give(thing, ExamplePackId);

        using var drawn = new DrawnTextures();
        yield return Wait.Ticks(260);
        /// The chest also has its body, which is always that of the whole image
        ctx.Equal(4, drawn.Count("Craftable/Chest/"), "Textures of the chest");
        ctx.Equal(3, drawn.Count("Craftable/Auto-Petter/"), "Textures of the auto-petter");
        ctx.Equal(4, drawn.Count("Furniture/Wall Sconce/"), "Textures of the sconce");
        ctx.Equal(3, drawn.Count("Furniture/Tree of the Winter Star/"), "Textures of the tree");
    }

    static IEnumerable<Wait> Offsets(TestContext ctx)
    {
        RequirePack(ctx);
        foreach (var wait in WarpToFarm())
            yield return wait;

        var jars = Enumerable.Range(0, 8).Select(_ => PlaceObject(ctx, "(BC)15")).ToList();
        var hives = Enumerable.Range(0, 8).Select(_ => PlaceObject(ctx, "(BC)10")).ToList();
        foreach (var thing in jars.Concat(hives))
            Give(thing, SwatchPackId);

        for (var i = 0; i < 20; i++)
        {
            ctx.True(jars.Select(FrameOf).Distinct().Count() > 1, "Not all jars show the same frame");
            ctx.Equal(1, hives.Select(FrameOf).Distinct().Count(), "Different frames of the bee houses");
            yield return Wait.Ticks(6);
        }
    }

    static IEnumerable<Wait> NewKinds(TestContext ctx)
    {
        RequirePack(ctx);
        foreach (var wait in WarpToFarm())
            yield return wait;

        var location = Game1.currentLocation;
        foreach (var feature in (TerrainFeature[])[new Flooring("3"), new Flooring("3"), new Flooring("3"), new Tree(Tree.mahoganyTree, 5)])
        {
            var tile = FindFreeTile(ctx, location, Game1.player.Tile + new Vector2(feature is Tree ? 3 : 0, 0));
            location.terrainFeatures.Add(tile, feature);
            ctx.Defer(() => location.terrainFeatures.Remove(tile));
            Give(feature, SwatchPackId);
        }
        var goat = CreateAnimal("Goat");
        goat.growFully();
        PlaceCreature(ctx, goat);
        Give(goat, SwatchPackId);

        using var drawn = new DrawnTextures();
        yield return Wait.Ticks(90);
        ctx.Equal(3, drawn.Count("Flooring/Crystal Floor/"), "Textures of the path");
        ctx.Equal(3, drawn.Count("Tree/Mahogany/"), "Textures of the tree");
        ctx.Equal(3, drawn.Count("Character/Goat/"), "Textures of the goat");
    }

    static IEnumerable<Wait> PaintedBuilding(TestContext ctx)
    {
        RequirePack(ctx);
        foreach (var wait in WarpToFarm())
            yield return wait;

        var farm = Game1.getFarm();
        var building = new Building("Big Shed", Game1.player.Tile + new Vector2(-2, 1));
        building.daysOfConstructionLeft.Value = 0;
        farm.buildings.Add(building);
        ctx.Defer(() => farm.buildings.Remove(building));
        Give(building, SwatchPackId);

        IEnumerable<Wait> Watch(Dictionary<Texture2D, Color> bottoms)
        {
            for (var i = 0; i < 100; i++)
            {
                var texture = building.texture.Value;
                if (!bottoms.ContainsKey(texture))
                    bottoms[texture] = PixelsOf(texture)(1, texture.Height - 2);
                ctx.Equal(new Point(112, 128), texture.Bounds.Size, "Size of what's drawn");
                yield return Wait.Ticks(1);
            }
        }

        Dictionary<Texture2D, Color> normal = [];
        foreach (var wait in Watch(normal))
            yield return wait;
        ctx.Equal(3, normal.Count, "Textures of the building");
        ctx.Equal(3, normal.Values.Distinct().Count(), "Colors of its frames");

        building.netBuildingPaintColor.Value.Color1Default.Value = false;
        building.netBuildingPaintColor.Value.Color1Hue.Value = 120;
        building.netBuildingPaintColor.Value.Color1Saturation.Value = 80;
        building.resetTexture();
        Dictionary<Texture2D, Color> painted = [];
        foreach (var wait in Watch(painted))
            yield return wait;
        ctx.Equal(3, painted.Count, "Textures of the painted building");
        ctx.False(painted.Values.Intersect(normal.Values).Any(), "Every frame is painted");
    }

    static IEnumerable<Wait> NothingSaved(TestContext ctx)
    {
        RequirePack(ctx);
        foreach (var wait in WarpToFarm())
            yield return wait;
        var jar = PlaceObject(ctx, "(BC)15");
        Give(jar, SwatchPackId);
        yield return Wait.Ticks(90);

        var before = jar.modData.Pairs.OrderBy(pair => pair.Key).ToList();
        using var counter = new TextureCreationCounter();
        yield return Wait.Ticks(90);
        ctx.Equal(0, TextureCreationCounter.Textures, "Textures made after all frames were shown");
        ctx.Equal(string.Join(", ", before), string.Join(", ", jar.modData.Pairs.OrderBy(pair => pair.Key)), "What's saved with it");
    }

    ///////////////////////////////////////////////////////////////

    static int FrameOf(Object thing) => PatchDrawMod.Patches.PatchTemplate.GetTextureForUse(IPaintable.From(thing))!.CurrentFrame(thing);

    static void Place(TestContext ctx, Object thing)
    {
        var location = Game1.currentLocation;
        var tile = FindFreeTile(ctx, location, Game1.player.Tile);
        thing.TileLocation = tile;
        if (thing is Furniture furniture)
        {
            location.furniture.Add(furniture);
            ctx.Defer(() => location.furniture.Remove(furniture));
            return;
        }
        location.objects.Add(tile, thing);
        ctx.Defer(() => location.objects.Remove(tile));
    }

    static Furniture CreateFurniture(string name) =>
        Furniture.GetFurnitureInstance(Game1.content.Load<Dictionary<string, string>>("Data\\Furniture").First(pair => pair.Value.StartsWith($"{name}/")).Key);

    /// Everything that's drawn, by whoever, until it's disposed
    sealed class DrawnTextures : IDisposable
    {
        static readonly HashSet<Texture2D> Seen = [];
        readonly Harmony harmony = new("PeacefulEnd.AlternativeTextures.InGameTests.DrawnTextures");

        public DrawnTextures()
        {
            Seen.Clear();
            harmony.Patch(
                AccessTools.Method(typeof(SpriteBatch), "CheckValid", [typeof(Texture2D)]) ?? throw new MissingMethodException("SpriteBatch.CheckValid"),
                prefix: new HarmonyMethod(typeof(DrawnTextures), nameof(OnDraw))
            );
        }

        static void OnDraw(Texture2D texture) => Seen.Add(texture);

        public int Count(string name) => Seen.Count(texture => texture.Name?.Replace('\\', '/').Contains(name) is true);

        public void Dispose() => harmony.UnpatchAll(harmony.Id);
    }
}
#endif
