#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Newtonsoft.Json;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using static AlternativeTextures.InGameTests.TestHelpers;
using Object = StardewValley.Object;

namespace AlternativeTextures.InGameTests.Tests;

/// Draws about 130 things without and with a skin, with the mod's own patches and with Injection, and writes down every sprite
static class DrawComparison
{
    public static IEnumerable<InGameTest> Get() => [new("Compare: what the game draws, and what we draw", Compare)];

    sealed record Case(string Name, object Thing, WorldObject? Paint, Action<SpriteBatch> Draw);

    static int variation = 1000;

    static string PackId => AlternativeTextures.textureManager.GetAllTextures().First().PackManifest.UniqueID;

    static readonly HashSet<UniqueTextureIdentifier> added = [];

    static void GiveSkin(WorldObject thing, object item)
    {
        var (width, height) = item switch
        {
            Furniture furniture => (furniture.sourceRect.Width, furniture.sourceRect.Height),
            Object { bigCraftable.Value: true } => (16, 32),
            _ => (16, 16),
        };
        var paintable = IPaintable.From(thing) ?? throw new InvalidOperationException("can't have a skin");
        var size = new Point(1024, 512);
        var bytes = new byte[size.X * size.Y * 4];
        Array.Fill(bytes, (byte)255);
        var skin = new AlternativeTextureModel
        {
            ForModel = paintable.ModelIdentifier,
            Season = Game1.currentLocation.GetSeason(),
            PackManifest = AlternativeTextures.textureManager.GetAllTextures().First().PackManifest,
            Variation = variation,
            DisplayName = null,
            TextureWidth = width,
            TextureHeight = height,
            TextureRaw = new() { Width = size.X, Height = size.Y, Bytes = bytes },
        };
        if (added.Add(skin.UniqueIdentifier))
            AlternativeTextures.textureManager.AddAlternativeTexture(skin);
        paintable.ApplyTexture(skin.UniqueIdentifierWithoutSeason);
    }

    static IEnumerable<Wait> Compare(TestContext ctx)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        yield return Wait.Draws(2);

        var location = Game1.currentLocation;
        /// The same tile every time: positions and some of the random looks depend on it
        var tile = FindFreeTile(ctx, location, Game1.player.Tile);

        void CleanUp()
        {
            location.objects.Remove(tile);
            location.terrainFeatures.Remove(tile);
            foreach (var next in new Vector2[] { new(-1, 0), new(1, 0), new(0, -1), new(0, 1) })
                if (location.objects.TryGetValue(tile + next, out var neighbour) && neighbour is Fence)
                    location.objects.Remove(tile + next);
        }

        Dictionary<string, List<string>> Draws(bool skins)
        {
            Dictionary<string, List<string>> results = [];
            foreach (var (name, create) in Cases(ctx, tile))
            {
                CleanUp();
                variation = 1000;
                Game1.random = new Random(1);
                var item = create();
                if (skins && item.Paint is { } paint)
                    GiveSkin(paint, item.Thing);
                Game1.random = new Random(1);
                Game1.currentGameTime = new(TimeSpan.FromMilliseconds(123456), TimeSpan.FromMilliseconds(16));
                results[name] = [.. DrawRecorder.Record(item.Draw).Select(x => x.ToString().Replace(PackId + "/", "SKIN/"))];
            }
            return results;
        }

        /// For one thing, in microseconds
        double Time(bool skin)
        {
            CleanUp();
            var (_, create) = Cases(ctx, tile).First(x => x.Item1 == "furnace");
            var item = create();
            if (skin)
                GiveSkin(item.Paint!, item.Thing);
            using var batch = new SpriteBatch(Game1.graphics.GraphicsDevice);
            var best = double.MaxValue;
            for (var round = 0; round < 60; round++)
            {
                batch.Begin();
                var start = System.Diagnostics.Stopwatch.GetTimestamp();
                for (var i = 0; i < 1000; i++)
                    item.Draw(batch);
                best = Math.Min(best, (System.Diagnostics.Stopwatch.GetTimestamp() - start) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
                batch.End();
            }
            return best;
        }

        var time = Game1.currentGameTime;
        var random = Game1.random;
        try
        {
            var vanilla = Draws(false);
            var ours = Draws(true);
            ctx.Note($"Copied: {Time(false):0.000} us without a skin, {Time(true):0.000} us with one");
            var calls = Injection.Install();
            var untouched = Draws(false);
            var injected = Draws(true);
            ctx.Note($"Injected: {Time(false):0.000} us without a skin, {Time(true):0.000} us with one");
            var folder = Path.GetDirectoryName(Environment.GetEnvironmentVariable("AT_TEST_RESULTS"))!;
            File.WriteAllText(Path.Combine(folder, "draws.json"), JsonConvert.SerializeObject(new { vanilla, ours, untouched, injected, calls }, Formatting.Indented));
        }
        finally
        {
            Game1.currentGameTime = time;
            Game1.random = random;
        }
    }

    static IEnumerable<(string, Func<Case>)> Cases(TestContext ctx, Vector2 tile)
    {
        var location = Game1.currentLocation;

        (string, Func<Case>) Object(string name, Func<Object> create, Action<Object>? change = null, bool furniture = false) =>
            (name, () =>
            {
                var thing = create();
                thing.Location = location;
                thing.TileLocation = tile;
                location.objects.Remove(tile);
                if (thing is not Furniture)
                {
                    location.objects.Add(tile, thing);
                    ctx.Defer(() => location.objects.Remove(tile));
                }
                (thing as Chest)?.resetLidFrame();
                change?.Invoke(thing);
                return new(name, thing, thing, batch =>
                {
                    Furniture.isDrawingLocationFurniture = furniture;
                    try { thing.draw(batch, (int)tile.X, (int)tile.Y, 1f); }
                    finally { Furniture.isDrawingLocationFurniture = false; }
                });
            });
        (string, Func<Case>) Item(string name, string id, Action<Object>? change = null) => Object(name, () => ItemRegistry.Create<Object>(id), change);
        Func<Object> Named(string name) => () => Furniture.GetFurnitureInstance(Game1.content.Load<Dictionary<string, string>>("Data\\Furniture").First(pair => pair.Value.StartsWith($"{name}/")).Key);

        (string, Func<Case>) Feature(string name, Func<TerrainFeature> create, Action<TerrainFeature>? change = null) =>
            (name, () =>
            {
                var feature = create();
                location.objects.Remove(tile);
                location.terrainFeatures.Remove(tile);
                if (feature is not (ResourceClump or Bush))
                    location.terrainFeatures.Add(tile, feature);
                feature.Location = location;
                feature.Tile = tile;
                ctx.Defer(() => location.terrainFeatures.Remove(tile));
                change?.Invoke(feature);
                return new(name, feature, feature, batch => feature.draw(batch));
            });
        (string, Func<Case>) Crop(string name, string seed, int phase, bool pot = false, Action<Crop>? change = null) =>
            (name, () =>
            {
                location.objects.Remove(tile);
                location.terrainFeatures.Remove(tile);
                HoeDirt dirt;
                if (pot)
                {
                    var garden = new IndoorPot(tile) { Location = location };
                    location.objects.Add(tile, garden);
                    dirt = garden.hoeDirt.Value;
                }
                else
                    location.terrainFeatures.Add(tile, dirt = new HoeDirt(1, location));
                ctx.Defer(() => { location.terrainFeatures.Remove(tile); location.objects.Remove(tile); });
                var crop = new Crop(seed, (int)tile.X, (int)tile.Y, location);
                dirt.crop = crop;
                crop.currentPhase.Value = Math.Min(phase, crop.phaseDays.Count - 1);
                change?.Invoke(crop);
                crop.updateDrawMath(tile);
                return new(name, dirt, dirt, batch =>
                {
                    if (pot) crop.drawWithOffset(batch, tile, Color.White, 0f, new Vector2(32f, 8f));
                    else crop.draw(batch, tile, Color.White, 0f);
                });
            });

        static Object Held(string id, int quality = 0) => ItemRegistry.Create<Object>(id, 1, quality);
        static void Ready(Object thing) { thing.heldObject.Value = Held("(O)334"); thing.readyForHarvest.Value = true; }

        yield return Item("furnace", "(BC)13");
        yield return Item("furnace shaking", "(BC)13", x => x.shakeTimer = 100);
        yield return Item("furnace working", "(BC)13", x => { x.MinutesUntilReady = 100; x.showNextIndex.Value = true; });
        yield return Item("furnace ready", "(BC)13", Ready);
        yield return Item("keg ready with wine", "(BC)12", x => { x.heldObject.Value = ItemRegistry.GetObjectTypeDefinition().CreateFlavoredItem(StardewValley.Object.PreserveType.Wine, Held("(O)254")); x.readyForHarvest.Value = true; });
        yield return Item("keg ready with gold", "(BC)12", x => { x.heldObject.Value = Held("(O)346", 2); x.readyForHarvest.Value = true; });
        yield return Item("heavy furnace", "(BC)HeavyFurnace");
        yield return Item("loom working", "(BC)17", x => x.MinutesUntilReady = 100);
        yield return Item("tapper ready", "(BC)105", Ready);
        yield return Item("mushroom log ready", "(BC)MushroomLog", Ready);
        yield return Item("auto-petter", "(BC)272");
        yield return Item("scarecrow", "(BC)8");
        yield return Item("alien scarecrow with hat", "(BC)126", x => x.Quality = 3);
        yield return Item("lamp-post", "(BC)152");
        yield return Item("mini-obelisk", "(BC)238");
        yield return Item("statue of blessings", "(BC)StatueOfBlessings");
        yield return Item("sprinkler", "(O)621");
        yield return Item("sprinkler with nozzle", "(O)621", x => x.heldObject.Value = Held("(O)915"));
        yield return Item("sprinkler with enricher", "(O)621", x => x.heldObject.Value = Held("(O)913"));
        yield return Item("stone", "(O)2");
        yield return Item("twig", "(O)294");
        yield return Item("weeds", "(O)674");
        yield return Item("jack-o-lantern", "(O)746", null);
        yield return Item("artifact spot", "(O)590");
        yield return Item("seed spot", "(O)SeedSpot");
        yield return Item("lobster pot item", "(O)710");
        yield return Object("cask", () => new Cask(tile), x => { x.heldObject.Value = Held("(O)348", 2); });
        yield return Object("sign", () => new Sign(tile, "37"), x => ((Sign)x).displayItem.Value = Held("(O)334"));
        yield return Item("mannequin", "(M)MannequinMale");

        foreach (var id in (string[])["322", "323", "324", "298"])
            yield return Object($"fence {id}", () => new Fence(tile, id, false));
        yield return Object("fence with torch", () => new Fence(tile, "322", false), x => x.heldObject.Value = new Torch());
        yield return Object("fence broken", () => new Fence(tile, "322", false), x => ((Fence)x).health.Value = 0.5f);
        yield return Object("gate", () => new Fence(tile, "325", true));
        foreach (var (sides, open) in new[] { ("both", false), ("both", true), ("vertical", false), ("left", false), ("right", false), ("below", false) })
            yield return Object($"gate with fences {sides}{(open ? " open" : "")}", () => new Fence(tile, "325", true), x =>
            {
                Vector2[] offsets = sides switch { "both" => [new(-1, 0), new(1, 0)], "vertical" => [new(0, -1), new(0, 1)], "left" => [new(-1, 0)], "right" => [new(1, 0)], _ => [new(0, 1)] };
                foreach (var offset in offsets)
                {
                    var next = tile + offset;
                    if (location.objects.TryAdd(next, new Fence(next, "322", false)))
                        ctx.Defer(() => location.objects.Remove(next));
                }
                ((Fence)x).gatePosition.Value = open ? 88 : 0;
            });

        yield return Object("torch", () => new Torch());
        yield return Object("campfire on", () => new Torch("146", true), x => x.IsOn = true);
        yield return Object("campfire off", () => new Torch("146", true), x => x.IsOn = false);
        yield return Object("cookout kit on", () => new Torch("278", true), x => x.IsOn = true);
        yield return Object("brazier on", () => new Torch("144", true), x => x.IsOn = true);

        foreach (var id in (string[])["130", "232", "BigChest", "256", "216", "248"])
            yield return Object($"chest {id}", () => new Chest(true, tile, id));
        yield return Object("chest open", () => new Chest(true, tile, "130"), x => AccessTools.Field(typeof(Chest), "currentLidFrame").SetValue(x, 133));
        yield return Object("chest with color", () => new Chest(true, tile, "130"), x => ((Chest)x).playerChoiceColor.Value = Color.Red);
        yield return Object("big chest with color", () => new Chest(true, tile, "BigChest"), x => ((Chest)x).playerChoiceColor.Value = Color.Red);
        yield return Object("chest see-through", () => new Chest(true, tile, "130"));
        yield return Object("phone", () => new Phone(tile));
        yield return Object("indoor pot", () => new IndoorPot(tile));
        yield return Object("indoor pot watered", () => new IndoorPot(tile), x => { ((IndoorPot)x).hoeDirt.Value.state.Value = 1; x.showNextIndex.Value = true; });
        yield return Object("indoor pot fertilized", () => new IndoorPot(tile), x => ((IndoorPot)x).hoeDirt.Value.fertilizer.Value = "(O)368");
        yield return Object("indoor pot with crop", () => new IndoorPot(tile), x => ((IndoorPot)x).hoeDirt.Value.crop = new Crop("472", (int)tile.X, (int)tile.Y, location));
        yield return Object("indoor pot with flower", () => new IndoorPot(tile), x => x.heldObject.Value = Held("(O)18"));
        yield return Object("indoor pot with tea bush", () => new IndoorPot(tile), x => ((IndoorPot)x).bush.Value = new Bush(tile, 3, location) { inPot = { Value = true } });
        yield return Object("crab pot", () => new CrabPot());
        yield return Object("crab pot ready", () => new CrabPot(), x => { x.heldObject.Value = Held("(O)715"); x.readyForHarvest.Value = true; });
        yield return Object("wood chipper", () => new WoodChipper(tile));
        yield return Object("wood chipper working", () => new WoodChipper(tile), x => { ((WoodChipper)x).depositedItem.Value = Held("(O)709"); x.MinutesUntilReady = 100; x.shakeTimer = 500; });
        yield return Object("wood chipper ready", () => new WoodChipper(tile), Ready);

        foreach (var placed in (bool[])[true, false])
        {
            var suffix = placed ? "" : " in hand";
            yield return Object("chair" + suffix, Named("Oak Chair"), null, placed);
            yield return Object("chair turned" + suffix, Named("Oak Chair"), x => { ((Furniture)x).rotate(); }, placed);
            yield return Object("couch turned" + suffix, Named("Blue Couch"), x => { ((Furniture)x).rotate(); }, placed);
            yield return Object("table" + suffix, Named("Oak Table"), null, placed);
            yield return Object("double bed" + suffix, Named("Double Bed"), null, placed);
            yield return Object("fish tank" + suffix, () => new FishTankFurniture("2304", tile), null, placed);
            yield return Object("lamp" + suffix, Named("Country Lamp"), null, placed);
            yield return Object("dresser" + suffix, Named("Oak Dresser"), null, placed);
            yield return Object("tv" + suffix, Named("Plasma TV"), null, placed);
            yield return Object("rug" + suffix, Named("Burlap Rug"), null, placed);
        }
        yield return Object("table with item", Named("Oak Table"), x => x.heldObject.Value = Held("(O)334"), true);
        yield return Object("table with wine", Named("Oak Table"), x => x.heldObject.Value = ItemRegistry.GetObjectTypeDefinition().CreateFlavoredItem(StardewValley.Object.PreserveType.Wine, Held("(O)254")), true);
        yield return Object("table with furniture", Named("Oak Table"), x => x.heldObject.Value = Named("House Plant")(), true);
        yield return Object("lamp on", Named("Country Lamp"), x => ((Netcode.NetInt)AccessTools.Field(typeof(Furniture), "sourceIndexOffset").GetValue(x)!).Value = 1, true);
        yield return Object("fireplace on", Named("Brick Fireplace"), x => x.IsOn = true, true);
        yield return Object("sconce", Named("Wall Sconce"), null, true);
        yield return Object("chair someone sits on", Named("Oak Chair"), x => ((Furniture)x).sittingFarmers.Add(Game1.player.UniqueMultiplayerID, 0), true);
        yield return Object("tv on", Named("Plasma TV"), null, true);
        yield return Object("freshly planted", () => new RandomizedPlantFurniture("FreePlant", tile), null, true);
        yield return Object("fish tank with fish", () => new FishTankFurniture("2304", tile), x => ((FishTankFurniture)x).heldItems.Add(Held("(O)145")), true);

        foreach (var phase in (int[])[0, 2, 99])
            yield return Crop($"parsnip {phase}", "472", phase);
        yield return Crop("poppy", "453", 99);
        yield return Crop("poppy dead", "453", 99, false, crop => crop.dead.Value = true);
        yield return Crop("corn", "487", 99);
        yield return Crop("poppy in pot", "453", 99, true);
        yield return Crop("parsnip in pot", "472", 0, true);

        yield return Feature("giant cauliflower", () => new GiantCrop("Cauliflower", tile));
        yield return Feature("giant cauliflower shaking", () => new GiantCrop("Cauliflower", tile), x => AccessTools.Field(typeof(ResourceClump), "shakeTimer").SetValue(x, 50f));
        yield return Feature("stump", () => new ResourceClump(600, 2, 2, tile));
        yield return Feature("stump shaking", () => new ResourceClump(600, 2, 2, tile), x => AccessTools.Field(typeof(ResourceClump), "shakeTimer").SetValue(x, 50f));
        yield return Feature("quarry boulder", () => new ResourceClump(148, 2, 2, tile, null, "TileSheets\\Objects_2"));
        yield return Feature("grass", () => new Grass(1, 4));
        yield return Feature("blue grass", () => new Grass(7, 4));
        foreach (var size in (int[])[0, 1, 2, 3, 4])
            yield return Feature($"bush {size}", () => new Bush(tile, size, location));
        yield return Feature("town bush", () => new Bush(tile, 1, location) { townBush = { Value = true } }, x => ((Bush)x).setUpSourceRect());
        yield return Feature("bush with berries", () => new Bush(tile, 1, location), x => { ((Bush)x).tileSheetOffset.Value = 1; ((Bush)x).setUpSourceRect(); });
        yield return Feature("oak", () => new Tree("1", 5));
        yield return Feature("path", () => new Flooring("3"));
        foreach (var stage in (int[])[0, 1, 2, 3, 4])
            yield return Feature($"cherry tree {stage}", () => new FruitTree("628", stage));
        yield return Feature("cherry tree with fruit", () => new FruitTree("628", 4), x => { for (var i = 0; i < 3; i++) ((FruitTree)x).fruit.Add(Held("(O)638")); });
        yield return Feature("cherry tree stump", () => new FruitTree("628", 4), x => ((FruitTree)x).stump.Value = true);
        yield return Feature("cherry tree struck by lightning", () => new FruitTree("628", 4), x => { ((FruitTree)x).struckByLightningCountdown.Value = 4; ((FruitTree)x).fruit.Add(Held("(O)638")); });

    }
}
#endif
