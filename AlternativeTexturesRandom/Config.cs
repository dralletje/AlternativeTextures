using System.Collections.Generic;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Monsters;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace AlternativeTexturesRandom;

/// config.json. What's on by default is what Alternative Textures itself used to do.
public sealed class Config
{
    public bool Trees { get; set; } = true;
    public bool FruitTrees { get; set; } = true;
    public bool Crops { get; set; } = true;
    public bool Grass { get; set; } = true;
    public bool ArtifactSpots { get; set; } = true;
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

    public bool IsOnFor(object thing) =>
        thing switch
        {
            Tree => Trees,
            FruitTree => FruitTrees,
            HoeDirt => Crops,
            StardewValley.TerrainFeatures.Grass => Grass,
            StardewValley.TerrainFeatures.Flooring => Flooring,
            FarmAnimal => FarmAnimals,
            Monster => Monsters,
            Building => Buildings,
            StardewValley.Objects.Furniture => Furniture,
            Object { QualifiedItemId: "(O)590" } => ArtifactSpots,
            Object => Objects,
            _ => false,
        };
}
