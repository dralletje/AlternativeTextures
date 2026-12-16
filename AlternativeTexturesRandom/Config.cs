using System.Collections.Generic;
using Dral.Stardew;
using StardewValley;
using StardewValley.Monsters;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace AlternativeTexturesRandom;

/// config.json. What's on by default is what the world makes, not what the player places.
public sealed class Config
{
    public bool Trees { get; set; } = true;
    public bool FruitTrees { get; set; } = true;
    public bool Crops { get; set; } = true;
    public bool Grass { get; set; } = true;
    public bool ArtifactSpots { get; set; } = true;

    /// Large stumps, logs and boulders, and the large rocks in the mines
    public bool ResourceClumps { get; set; } = true;
    public bool FarmAnimals { get; set; } = true;
    public bool Monsters { get; set; } = true;

    public bool Objects { get; set; } = false;
    public bool Furniture { get; set; } = false;
    public bool Flooring { get; set; } = false;
    public bool Buildings { get; set; } = false;

    /// Whether the game's own look is one of the options
    public bool IncludeNormalLook { get; set; } = true;

    /// Ids of skins, or of whole packs, that should never be picked
    public List<string> NeverPick { get; set; } = new();

    public bool IsOnFor(WorldObject thing) =>
        thing switch
        {
            WorldObject.TerrainFeature(var feature) => feature switch
            {
                Tree => Trees,
                FruitTree => FruitTrees,
                /// Giant crops are clumps for the game, but not for who grew them
                HoeDirt or GiantCrop => Crops,
                ResourceClump => ResourceClumps,
                StardewValley.TerrainFeatures.Grass => Grass,
                StardewValley.TerrainFeatures.Flooring => Flooring,
                _ => false,
            },
            WorldObject.Creature(FarmAnimal) => FarmAnimals,
            WorldObject.Creature(Monster) => Monsters,
            WorldObject.Building => Buildings,
            WorldObject.Object(StardewValley.Objects.Furniture) => Furniture,
            WorldObject.Object({ QualifiedItemId: "(O)590" }) => ArtifactSpots,
            WorldObject.Object => Objects,
            _ => false,
        };
}
