using System;
using System.Collections.Generic;
using AlternativeTextures.Framework;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using StardewValley;

namespace AlternativeTextures.ContentPackLoaderMod;

record VariationFromFile
{
    public required int Id { get; set; }
    public string? Name { get; set; }
    public List<string> Keywords { get; set; } = [];
    public List<AnimationModel> Animation { get; set; } = [];
    public List<int[]> Tints { get; set; } = [];

    [JsonExtensionData]
    public IDictionary<string, JToken>? Extra;
}

record AlternativeTextureFile
{
    public required TextureType Type;
    public required int TextureWidth;
    public required int TextureHeight;

    public int Variations = 1;
    public string? ItemName = null;
    public string? ItemId = null;
    public List<string> CollectiveNames = [];
    public List<string> CollectiveIds = [];

    public List<string> Keywords = [];
    public List<Season> Seasons = []; // For use by mod user to determine which seasons the texture is valid for

    // public int? DefaultVariation;
    public List<VariationFromFile> ManualVariations = [];

    /// For the variations without their own
    public List<AnimationModel> Animation = [];

    /// Normally not everything with the same skin moves at the same moment. With this it does, like for a row of lights.
    public bool AnimateInSync;

    public bool IgnoreBuildingColorMask; // Only usable by Type == "Building"

    [Obsolete("No longer used due SMAPI 3.14.0 allowing for passive invalidation checks.")]
    public bool EnableContentPatcherCheck;

    [JsonExtensionData]
    public IDictionary<string, JToken>? Extra { get; set; }
}
