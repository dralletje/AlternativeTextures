using Dral.Stardew.Drawing;
using Dral.Stardew.Sprites;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace Dral.Stardew.Tests;

public class TreeTests(GameLibrary game)
{
    static Tree Create(string type, Season season, int stage = 5, GameLocation? location = null)
    {
        Game1.season = season;
        var tree = new Tree(type, stage) { Tile = GameLibrary.Tile };
        tree.hasSeed.Value = false;
        tree.hasMoss.Value = false;
        tree.flipped.Value = false;
        tree.wasShakenToday.Value = false;
        location ??= new GameLocation();
        location.terrainFeatures.Add(tree.Tile, tree);
        /// When a tree finds out what season it is
        tree.performPlayerEntryAction();
        return tree;
    }

    void AssertSame(string name, Tree tree)
    {
        var drawable = DrawableWorldObject.From(tree);
        Assert.NotNull(drawable);
        Assert.NotNull(drawable.GameSheet(tree.Location));
        game.AssertSame($"Tree {name}", drawable.Sprite(drawable.GameSheet(tree.Location)!), tree.draw);
    }

    /// Every tree in the game, in every season
    [Fact]
    public void Full_grown()
    {
        Assert.Multiple(
            [
                .. from type in Tree.GetWildTreeDataDictionary().Keys
                from season in Enum.GetValues<Season>()
                select (Action)(() => AssertSame($"{type} {season}", Create(type, season))),
            ]
        );
    }

    [Fact]
    public void Every_growth_stage() =>
        Assert.Multiple([.. Enumerable.Range(0, 5).Select(stage => (Action)(() => AssertSame($"stage {stage}", Create("1", Season.Spring, stage))))]);

    [Fact]
    public void With_seed_or_moss_or_flipped_or_fertilized()
    {
        Assert.Multiple(
            () =>
            {
                var tree = Create("1", Season.Spring);
                tree.hasMoss.Value = true;
                AssertSame("moss", tree);
            },
            () =>
            {
                var tree = Create("6", Season.Summer);
                tree.hasSeed.Value = true;
                AssertSame("seed", tree);
            },
            () =>
            {
                var tree = Create("3", Season.Spring);
                tree.flipped.Value = true;
                AssertSame("flipped", tree);
            },
            () =>
            {
                var tree = Create("1", Season.Spring, stage: 3);
                tree.fertilized.Value = true;
                tree.flipped.Value = true;
                AssertSame("fertilized", tree);
            }
        );
    }

    [Fact]
    public void Always_spring_in_the_desert() =>
        AssertSame("desert in fall", Create("1", Season.Fall, location: new StardewValley.Locations.Desert()));

    [Fact]
    public void Stump()
    {
        var tree = Create("2", Season.Fall);
        tree.stump.Value = true;
        tree.health.Value = 2f;
        AssertSame("stump", tree);
    }

    [Fact]
    public void Shaking()
    {
        var tree = Create("1", Season.Spring);
        tree.shakeRotation = 0.1f;
        AssertSame("shaking", tree);
    }
}

public class FlooringTests(GameLibrary game)
{
    /// A floor with the same floor on these sides of it
    static Flooring Create(string id, FloorNeighbours neighbours, Season season = Season.Spring, string? otherFloor = null)
    {
        Game1.season = season;
        /// Shadows aren't part of our descriptions
        Game1.floorPathData[id].ShadowType = StardewValley.GameData.FloorsAndPaths.FloorPathShadowType.None;

        var location = new GameLocation();
        var floor = new Flooring(id);
        location.terrainFeatures.Add(GameLibrary.Tile, floor);
        foreach (var (side, x, y) in Sides.Where(side => neighbours.HasFlag(side.side)))
            location.terrainFeatures.Add(GameLibrary.Tile + new Vector2(x, y), new Flooring(otherFloor ?? id));
        return floor;
    }

    static readonly (FloorNeighbours side, int x, int y)[] Sides =
    [
        (FloorNeighbours.North, 0, -1),
        (FloorNeighbours.East, 1, 0),
        (FloorNeighbours.South, 0, 1),
        (FloorNeighbours.West, -1, 0),
        (FloorNeighbours.NorthEast, 1, -1),
        (FloorNeighbours.NorthWest, -1, -1),
        (FloorNeighbours.SouthEast, 1, 1),
        (FloorNeighbours.SouthWest, -1, 1),
    ];

    void AssertSame(string name, Flooring floor)
    {
        var drawable = DrawableWorldObject.From(floor);
        Assert.NotNull(drawable);
        Assert.NotNull(drawable.GameSheet(floor.Location));
        game.AssertSame($"Floor {name}", drawable.Sprite(drawable.GameSheet(floor.Location)!), floor.draw);
    }

    /// Every floor in the game: alone, in a row, and surrounded except for the corners; in spring and winter
    [Fact]
    public void Every_floor() =>
        Assert.Multiple(
            [
                .. from id in Game1.floorPathData.Keys.ToList()
                from season in new[] { Season.Spring, Season.Winter }
                from neighbours in new[] { FloorNeighbours.None, FloorNeighbours.East | FloorNeighbours.West, (FloorNeighbours)15 }
                select (Action)(() => AssertSame($"{id} {season} {(int)neighbours}", Create(id, neighbours, season))),
            ]
        );

    [Fact]
    public void Every_combination_of_neighbours() =>
        Assert.Multiple([.. Enumerable.Range(0, 256).Select(sides => (Action)(() => AssertSame($"neighbours {sides}", Create("0", (FloorNeighbours)sides))))]);

    [Fact]
    public void Doesnt_join_other_floors()
    {
        var floor = Create("0", FloorNeighbours.All, otherFloor: "1");
        Assert.Equal(FloorNeighbours.None, DrawableWorldObject.From(floor)!.Neighbours);
        AssertSame("next to another kind", floor);
    }
}
