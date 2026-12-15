using System;
using Dral.Stardew.Sprites;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.GameData.FloorsAndPaths;
using StardewValley.GameData.WildTrees;

namespace Dral.Stardew;

/// Describes live objects in the game as DrawableWorldObjects. Reads the game's data directly instead of through the
/// objects where mods replace what those say, so this is always about the thing itself.
public static class DrawableWorldObject_From
{
    extension(DrawableWorldObject)
    {
        /// null for the kinds of things that don't have a description yet
        public static DrawableWorldObject? From(WorldObject worldObject) =>
            worldObject switch
            {
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.Tree tree) => From(tree),
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.Flooring flooring) => From(flooring),
                _ => null,
            };

        public static DrawableWorldObject.Tree? From(StardewValley.TerrainFeatures.Tree tree) =>
            StardewValley.TerrainFeatures.Tree.TryGetData(tree.treeType.Value, out var data)
                ? new(tree.treeType.Value)
                {
                    GrowthStage = tree.growthStage.Value,
                    Health = tree.health.Value,
                    Stump = tree.stump.Value,
                    Flipped = tree.flipped.Value,
                    HasMoss = tree.hasMoss.Value,
                    Fertilized = tree.fertilized.Value,
                    ShakeRotation = tree.shakeRotation,
                    Leafy = IsLeafy(data, tree.Location),
                    AlternateTop =
                        (data.UseAlternateSpriteWhenSeedReady && tree.hasSeed.Value)
                        || (data.UseAlternateSpriteWhenNotShaken && !tree.wasShakenToday.Value),
                }
                : null;

        public static DrawableWorldObject.Flooring? From(StardewValley.TerrainFeatures.Flooring flooring) =>
            StardewValley.TerrainFeatures.Flooring.TryGetData(flooring.whichFloor.Value, out var data)
                ? new(flooring.whichFloor.Value)
                {
                    Neighbours = NeighboursOf(flooring),
                    Connection = data.ConnectType switch
                    {
                        FloorPathConnectType.Path => FloorConnection.Path,
                        FloorPathConnectType.CornerDecorated => FloorConnection.CornerDecorated,
                        FloorPathConnectType.Random => FloorConnection.Random,
                        _ => FloorConnection.Default,
                    },
                    CornerSize = data.CornerSize,
                    RandomView = flooring.whichView.Value,
                }
                : null;
    }

    static bool IsLeafy(WildTreeData data, GameLocation? location) =>
        data.IsLeafy
        && (location is null || ((data.IsLeafyInWinter || !location.IsWinterHere()) && (data.IsLeafyInFall || !location.IsFallHere())));

    static readonly (FloorNeighbours side, Vector2 offset)[] Offsets =
    [
        (FloorNeighbours.North, new(0, -1)),
        (FloorNeighbours.East, new(1, 0)),
        (FloorNeighbours.South, new(0, 1)),
        (FloorNeighbours.West, new(-1, 0)),
        (FloorNeighbours.NorthEast, new(1, -1)),
        (FloorNeighbours.NorthWest, new(-1, -1)),
        (FloorNeighbours.SouthEast, new(1, 1)),
        (FloorNeighbours.SouthWest, new(-1, 1)),
    ];

    /// The game keeps these in a private field
    static FloorNeighbours NeighboursOf(StardewValley.TerrainFeatures.Flooring flooring)
    {
        var neighbours = FloorNeighbours.None;
        if (flooring.Location is not { } location)
            return neighbours;
        foreach (var (side, offset) in Offsets)
        {
            var tile = flooring.Tile + offset;
            var joins =
                (location.map is not null && !location.isTileOnMap(tile))
                || (
                    location.terrainFeatures.TryGetValue(tile, out var feature)
                    && feature is StardewValley.TerrainFeatures.Flooring other
                    && other.whichFloor.Value == flooring.whichFloor.Value
                );
            if (joins)
                neighbours |= side;
        }
        return neighbours;
    }
}
