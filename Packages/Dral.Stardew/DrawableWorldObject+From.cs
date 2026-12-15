using System;
using System.Linq;
using System.Reflection;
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
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.Bush bush) => From(bush),
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.FruitTree tree) => From(tree),
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.Grass grass) => From(grass),
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.HoeDirt { crop: { } crop }) => From(crop),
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

        public static DrawableWorldObject.Bush? From(StardewValley.TerrainFeatures.Bush bush) =>
            Enum.IsDefined((BushSize)bush.size.Value)
                ? new((BushSize)bush.size.Value)
                {
                    Flipped = bush.flipped.Value,
                    Berries = bush.tileSheetOffset.Value == 1,
                    Town = bush.townBush.Value,
                    TeaStage = Math.Clamp(bush.getAge() / 10, 0, 2),
                    Shadow = bush.drawShadow.Value,
                    Sheltered = bush.IsSheltered(),
                }
                : null;

        public static DrawableWorldObject.FruitTree From(StardewValley.TerrainFeatures.FruitTree tree) =>
            new(tree.treeId.Value)
            {
                GrowthStage = tree.growthStage.Value,
                Season = tree.IgnoresSeasonsHere() ? LeafSeason.Summer : (LeafSeason)(tree.Location?.GetSeason() ?? Game1.season),
                Stump = tree.stump.Value,
                Flipped = tree.flipped.Value,
                ShakeRotation = tree.shakeRotation,
                StruckByLightning = tree.struckByLightningCountdown.Value > 0,
                OnGreenhouseTile = tree.GreenHouseTileTree,
                SaplingOffset = new(SaplingOffset(tree.Tile.X)),
            };

        public static DrawableWorldObject.Grass From(StardewValley.TerrainFeatures.Grass grass)
        {
            var variants = (int[])GrassVariants.GetValue(grass)!;
            var x = (int[])GrassX.GetValue(grass)!;
            var y = (int[])GrassY.GetValue(grass)!;
            var flipped = (bool[])GrassFlipped.GetValue(grass)!;
            return new(grass.grassType.Value)
            {
                Tufts =
                [
                    .. Enumerable
                        .Range(0, Math.Clamp(grass.numberOfWeeds.Value, 0, variants.Length))
                        .Select(i => new GrassTuft(variants[i], new((i % 2 * 8) + x[i] - 1, (i / 2 * 8) + y[i] - 7.5f), flipped[i])),
                ],
            };
        }

        /// null for forage (spring onions and ginger), and for crops that aren't in the game's data
        public static DrawableWorldObject.Crop? From(Crop crop)
        {
            if (crop.forageCrop.Value || crop.IsErrorCrop())
                return null;

            var isDead = crop.dead.Value;
            var isTinted = !isDead && crop.tintColor.Value != Color.White && crop.currentPhase.Value == crop.phaseDays.Count - 1;
            return new(crop.netSeedIndex.Value ?? crop.whichForageCrop.Value)
            {
                /// The sheet has two crops next to each other
                Sprite = isDead ? 0 : crop.sourceRect.X % 128 / 16,
                TintedSprite = isTinted ? crop.coloredSourceRect.X % 128 / 16 : null,
                Tint = crop.tintColor.Value,
                Flipped = crop.flip.Value,
                Offset = (crop.drawPosition - (crop.tilePosition * 64f) - new Vector2(32)) / 4f,
                DeadSprite = isDead ? (crop.sourceRect.X - 192) / 16 : null,
            };
        }
    }

    static float SaplingOffset(float tileX) =>
        (float)Math.Clamp(Math.Sin((double)(tileX * 200f) / (Math.PI * 2.0)) * -16.0, -8.0, 64.0) / 2f / 4f;

    static FieldInfo GrassField(string name) =>
        typeof(StardewValley.TerrainFeatures.Grass).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new MissingFieldException(nameof(StardewValley.TerrainFeatures.Grass), name);

    static readonly FieldInfo GrassVariants = GrassField("whichWeed");
    static readonly FieldInfo GrassX = GrassField("offset3");
    static readonly FieldInfo GrassY = GrassField("offset4");
    static readonly FieldInfo GrassFlipped = GrassField("flip");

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
