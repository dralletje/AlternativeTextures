using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Dral.Stardew.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.GameData.FloorsAndPaths;
using StardewValley.GameData.WildTrees;
using StardewValley.Locations;
using StardewValley.Objects;

namespace Dral.Stardew.Drawing;

/// Describes live objects in the game as DrawableWorldObjects. Reads the game's data directly instead of through the
/// objects where mods replace what those say, so this is always about the thing itself.
public static class DrawableWorldObject_From
{
    extension(DrawableWorldObject)
    {
        /// null for things we can't draw: those that aren't in the game's data (most likely because a mod was removed), and
        /// the wallpaper and floor of a room, which can also be from a mod's own sheet
        public static DrawableWorldObject? From(WorldObject worldObject) =>
            worldObject switch
            {
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.Tree tree) => From(tree),
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.Flooring flooring) => From(flooring),
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.Bush bush) => From(bush),
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.FruitTree tree) => From(tree),
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.Grass grass) => From(grass),
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.HoeDirt { crop: { } crop }) => From(crop),
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.GiantCrop crop) => From(crop),
                WorldObject.TerrainFeature(StardewValley.TerrainFeatures.ResourceClump clump) => From(clump),
                WorldObject.Object(Fence fence) => From(fence),
                WorldObject.Object(Furniture furniture) => From(furniture),
                WorldObject.Object(var placed) => From(placed),
                WorldObject.Building(var building) => From(building),
                WorldObject.Mailbox => new DrawableWorldObject.Mailbox(),
                WorldObject.Creature(var creature) => From(creature),
                _ => null,
            };

        public static DrawableWorldObject.Creature? From(Character creature) =>
            creature.Sprite is { } sprite && (sprite.overrideTextureName ?? sprite.textureName.Value) is { } texture
                ? new(texture) { SpriteSize = new(sprite.SpriteWidth, sprite.SpriteHeight) }
                : null;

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

        public static DrawableWorldObject.GiantCrop? From(StardewValley.TerrainFeatures.GiantCrop crop) =>
            crop.GetData() is { } data ? new(crop.Id) { Size = data.TileSize } : null;

        public static DrawableWorldObject.Clump From(StardewValley.TerrainFeatures.ResourceClump clump) =>
            new(clump.parentSheetIndex.Value, clump.textureName.Value) { Size = new(clump.width.Value, clump.height.Value) };

        public static DrawableWorldObject.Fence From(Fence fence)
        {
            /// The game adds up 10 for a fence on the left, 100 right, 500 below and 1000 above
            var sum = fence.getDrawSum();
            return new(fence.ItemId)
            {
                Neighbours =
                    (sum >= 1000 ? FenceNeighbours.North : 0)
                    | (sum % 1000 >= 500 ? FenceNeighbours.South : 0)
                    | (sum % 500 >= 100 ? FenceNeighbours.East : 0)
                    | (sum % 100 >= 10 ? FenceNeighbours.West : 0),
                IsGate = fence.isGate.Value,
                IsOpen = fence.gatePosition.Value == Fence.gateOpenedPosition,
                Broken = fence.health.Value <= 1f && !fence.repairQueued.Value,
            };
        }

        public static DrawableWorldObject.Furniture? From(Furniture furniture)
        {
            if (ItemRegistry.GetData(furniture.QualifiedItemId) is null)
                return null;
            var source = furniture.sourceRect.Value;
            var start = furniture.defaultSourceRect.Value;
            return new(furniture.QualifiedItemId)
            {
                Source = new(
                    source.X - start.X + (source.Width * SourceIndexOffset(furniture)),
                    source.Y - start.Y,
                    source.Width,
                    source.Height
                ),
                Depth = furniture.boundingBox.Height / 4,
                Flipped = furniture.Flipped,
                HasFront = furniture is BedFurniture or FishTankFurniture,
            };
        }

        public static DrawableWorldObject.PlacedObject From(StardewValley.Object placed) =>
            placed.bigCraftable.Value
                ? new(placed.QualifiedItemId) { SheetIndex = placed.ParentSheetIndex, SpriteOffset = SpriteOffset(placed), HandRotation = AutoPetterRotation }
                : new(placed.QualifiedItemId)
                {
                    SpriteSize = placed.QualifiedItemId is "(O)SeedSpot" ? new(17, 16) : new(16, 16),
                    /// Artifact and seed spots are part of the ground
                    Shadow = placed.Fragility is not 2 && placed.QualifiedItemId is not ("(O)590" or "(O)SeedSpot"),
                    Flipped = placed.Flipped && placed.QualifiedItemId is not "(O)SeedSpot",
                };

        public static DrawableWorldObject.Building? From(Building building)
        {
            if (building.GetData() is not { } data)
                return null;

            var season = (int)(building.GetParentLocation()?.GetSeason() ?? Game1.season);
            var seasonOffset = new Point(data.SeasonOffset.X * season, data.SeasonOffset.Y * season);
            var main =
                data.SourceRect.IsEmpty
                    ? Game1.content.Load<Texture2D>(Building.GetSkin(building.skinId.Value, data)?.Texture ?? data.Texture).Bounds
                    : data.SourceRect;
            if (building.buildingType.Value is "Greenhouse" && building.GetParentLocation() is Farm { greenhouseUnlocked.Value: false })
                main.Y -= main.Height;

            var result = new DrawableWorldObject.Building(building.buildingType.Value)
            {
                Skin = building.skinId.Value,
                Tiles = new(building.tilesWide.Value, building.tilesHigh.Value),
                Height = main.Height,
                Shadow = data.DrawShadow,
                HasLid = building is ShippingBin,
                Variant =
                    seasonOffset
                    + building.GetIndoors() switch
                    {
                        Cabin cabin => new(main.Width * Math.Min(cabin.upgradeLevel, 2), 0),
                        FarmHouse house => new(0, main.Height * Math.Min(house.upgradeLevel, 2)),
                        _ => Point.Zero,
                    },
                Layers = [],
            };

            var milliseconds = (int)(Game1.currentGameTime?.TotalGameTime.TotalMilliseconds ?? 0);
            switch (building)
            {
                case JunimoHut:
                    /// Alternative textures have the seasons too
                    return result with { Height = 64, Layers = [new(new(season * 48, 0, 48, 64), Vector2.Zero)] };

                case FishPond pond:
                    return result with
                    {
                        Height = 80,
                        Layers =
                        [
                            new(new(0, 80, 80, 80), Vector2.Zero)
                            {
                                Color = pond.overrideWaterColor.Value == Color.White ? new(60, 126, 150) : pond.overrideWaterColor.Value,
                            },
                            new(new(0, 0, 80, 80), Vector2.Zero),
                            /// Light on the water
                            .. pond.overrideWaterColor.Value == Color.White
                                ? new BuildingLayer[] { new(new(16, 160, 48, 7), new(16, milliseconds % 2500 < 1250 ? 12 : 11)) }
                                : [],
                            .. pond.nettingStyle.Value < 3
                                ? new BuildingLayer[] { new(new(80, pond.nettingStyle.Value * 48, 80, 48), new(0, -32)) }
                                : [],
                        ],
                    };
            }

            var layers = new List<(float depth, BuildingLayer layer)>
            {
                (-data.SortTileOffset * 64f, new(main, data.DrawOffset) { HasVariants = true }),
            };
            if (building is PetBowl { watered.Value: true })
            {
                var water = main;
                water.X += main.Width;
                layers.Add(((-data.SortTileOffset * 64f) + 1.5f, new(water, data.DrawOffset) { HasVariants = true }));
            }
            foreach (var layer in data.DrawLayers ?? [])
            {
                if (layer.OnlyDrawIfChestHasContents is { } chest && building.GetBuildingChest(chest)?.isEmpty() is not false)
                    continue;
                var source = layer.GetSourceRect(milliseconds);
                source.Offset(seasonOffset);
                layers.Add(
                    (
                        layer.DrawInBackground ? float.MinValue : (-layer.SortTileOffset * 64f) + 1,
                        new(source, layer.DrawPosition + (layer.AnimalDoorOffset.ToVector2() * building.animalDoorOpenAmount.Value))
                        {
                            From = layer.Texture,
                        }
                    )
                );
            }
            return result with { Layers = [.. layers.OrderBy(x => x.depth).Select(x => x.layer)] };
        }
    }

    static float AutoPetterRotation => (float)(Game1.currentGameTime?.TotalGameTime.TotalSeconds ?? 0) * -1.5f;

    /// The same as Object.draw, without machine animations
    static int SpriteOffset(StardewValley.Object placed) =>
        placed switch
        {
            Mannequin mannequin => mannequin.facing.Value,
            { heldObject.Value: { } held } when placed.GetMachineData()?.IsIncubator is true =>
                FarmAnimal.GetAnimalDataFromEgg(held, placed.Location)?.IncubatorParentSheetOffset ?? 1,
            _ => placed.showNextIndex.Value ? 1 : 0,
        };

    static int SourceIndexOffset(Furniture furniture) => ((Netcode.NetInt)FurnitureSourceIndexOffset.GetValue(furniture)!).Value;

    static readonly FieldInfo FurnitureSourceIndexOffset =
        typeof(Furniture).GetField("sourceIndexOffset", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
        ?? throw new MissingFieldException(nameof(Furniture), "sourceIndexOffset");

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
