using Dral.Stardew.Drawing;
using Dral.Stardew.Sprites;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace Dral.Stardew.Tests;

public class PlantTests(GameLibrary game)
{
    static readonly Season[] Seasons = Enum.GetValues<Season>();

    static GameLocation LocationIn(Season season)
    {
        Game1.season = season;
        var location = new GameLocation();
        location.IsOutdoors = true;
        return location;
    }

    void AssertSame(string name, TerrainFeature feature)
    {
        var drawable = DrawableWorldObject.From(new WorldObject.TerrainFeature(feature));
        Assert.NotNull(drawable);
        Assert.NotNull(drawable.GameSheet(feature.Location));
        game.AssertSame(name, drawable.Sprite(drawable.GameSheet(feature.Location)!), feature.draw);
    }

    static Bush CreateBush(int size, Season season, bool town = false, bool berries = false, int age = 100, bool flipped = false, bool inPot = false)
    {
        Game1.stats.DaysPlayed = 200;
        var bush = new Bush { Tile = GameLibrary.Tile, Location = LocationIn(season) };
        bush.size.Value = size;
        bush.townBush.Value = town;
        bush.drawShadow.Value = size != 3;
        bush.datePlanted.Value = 200 - age;
        bush.tileSheetOffset.Value = berries ? 1 : 0;
        bush.flipped.Value = flipped;
        if (inPot)
        {
            bush.inPot.Value = true;
            bush.Location.IsOutdoors = false;
        }
        bush.setUpSourceRect();
        return bush;
    }

    [Fact]
    public void Bushes() =>
        Assert.Multiple(
            [
                .. from size in Enumerable.Range(0, 5)
                from season in Seasons
                from town in size <= 2 ? new[] { false, true } : [false]
                /// Small and large bushes never get berries
                from berries in size is 0 or 2 ? new[] { false } : [false, true]
                select (Action)(() =>
                    AssertSame($"Bush {size} {season}{(town ? " town" : "")}{(berries ? " berries" : "")}", CreateBush(size, season, town, berries))
                ),
            ]
        );

    [Fact]
    public void Flipped_growing_and_sheltered_bushes() =>
        Assert.Multiple(
            () => AssertSame("Bush flipped", CreateBush(1, Season.Spring, flipped: true)),
            () => AssertSame("Tea just planted", CreateBush(3, Season.Fall, age: 0)),
            () => AssertSame("Tea after 10 days", CreateBush(3, Season.Fall, age: 10)),
            () => AssertSame("Tea in a pot indoors in winter", CreateBush(3, Season.Winter, inPot: true))
        );

    static FruitTree CreateFruitTree(string id, Season season, int stage = 4)
    {
        var tree = new FruitTree(id, stage) { Tile = GameLibrary.Tile, Location = LocationIn(season) };
        tree.flipped.Value = false;
        tree.loadSprite();
        return tree;
    }

    [Fact]
    public void Fruit_trees() =>
        Assert.Multiple(
            [
                .. from id in Game1.fruitTreeData.Keys
                from season in Seasons
                select (Action)(() => AssertSame($"Fruit tree {id} {season}", CreateFruitTree(id, season))),
                .. from stage in Enumerable.Range(0, 4)
                select (Action)(() => AssertSame($"Fruit tree stage {stage}", CreateFruitTree("633", Season.Spring, stage))),
            ]
        );

    [Fact]
    public void Fruit_tree_stump_lightning_greenhouse_flipped_and_shaking()
    {
        void Check(string name, Action<FruitTree> change)
        {
            var tree = CreateFruitTree("633", Season.Summer);
            change(tree);
            AssertSame($"Fruit tree {name}", tree);
        }
        Assert.Multiple(
            () => Check("stump", tree => tree.stump.Value = true),
            () => Check("struck by lightning", tree => tree.struckByLightningCountdown.Value = 2),
            () => Check("on a greenhouse tile", tree => tree.GreenHouseTileTree = true),
            () => Check("flipped", tree => tree.flipped.Value = true),
            () => Check("shaking", tree => tree.shakeRotation = 0.1f)
        );
    }

    [Fact]
    public void Grass_of_every_type() =>
        Assert.Multiple(
            [
                .. from type in Enumerable.Range(1, 7)
                from season in Seasons
                from outdoors in new[] { true, false }
                from count in new[] { 1, 4 }
                select (Action)(() =>
                {
                    var location = LocationIn(season);
                    location.IsOutdoors = outdoors;
                    var grass = new Grass(type, count) { Tile = GameLibrary.Tile, Location = location };
                    grass.loadSprite();
                    grass.setUpRandom();
                    AssertSame($"Grass {type} {season} {(outdoors ? "outdoors" : "indoors")} {count}", grass);
                }),
            ]
        );

    static HoeDirt CreateCrop(string seed, Season season, int phase, bool dead = false, bool regrowing = false)
    {
        var location = LocationIn(season);
        var dirt = new HoeDirt(0, location) { Tile = GameLibrary.Tile };
        var crop = new Crop(seed, (int)GameLibrary.Tile.X, (int)GameLibrary.Tile.Y, location);
        crop.currentPhase.Value = phase;
        crop.dead.Value = dead;
        crop.fullyGrown.Value = regrowing;
        crop.dayOfCurrentPhase.Value = regrowing ? 1 : 0;
        crop.updateDrawMath(GameLibrary.Tile);
        dirt.crop = crop;
        return dirt;
    }

    void AssertSameCrop(string name, HoeDirt dirt)
    {
        var drawable = DrawableWorldObject.From(dirt.crop);
        Assert.NotNull(drawable);
        var sheet = drawable.GameSheet(dirt.crop.currentLocation);
        Assert.NotNull(sheet);
        /// Only the crop, not the dirt
        game.AssertSame($"Crop {name}", drawable.Sprite(sheet), batch => dirt.crop.draw(batch, GameLibrary.Tile, Color.White, 0f));
    }

    [Fact]
    public void Every_crop_in_every_phase() =>
        Assert.Multiple(
            [
                .. from crop in Game1.cropData
                from phase in Enumerable.Range(0, crop.Value.DaysInPhase.Count + 1)
                select (Action)(() => AssertSameCrop($"{crop.Key} phase {phase}", CreateCrop(crop.Key, Season.Spring, phase))),
            ]
        );

    [Fact]
    public void Regrowing_dead_and_seasonal_crops() =>
        Assert.Multiple(
            [
                () => AssertSameCrop("regrowing", CreateCrop("473", Season.Spring, 5, regrowing: true)),
                () => AssertSameCrop("dead", CreateCrop("473", Season.Spring, 2, dead: true)),
                .. from season in Seasons
                select (Action)(() => AssertSameCrop($"fiber {season}", CreateCrop("885", season, 2))),
            ]
        );
}
