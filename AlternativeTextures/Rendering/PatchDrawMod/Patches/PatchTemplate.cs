using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using AlternativeTextures.PatchDrawMod.Patches.Entities;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.Characters;
using StardewValley.Locations;
using StardewValley.Mods;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using Object = StardewValley.Object;

namespace AlternativeTextures.PatchDrawMod.Patches;

internal abstract class PatchTemplate
{
    internal static string GetBuildingName(Building building)
    {
        // Tractor mod compatibility: -794739 is the ID used by Tractor Mod for determining if a Stable is really a garage
        if (building.maxOccupants.Value == -794739)
        {
            return "Tractor Garage";
        }
        else if (building.buildingType.Value == "Farmhouse")
        {
            return $"{building.buildingType.Value}_{Game1.MasterPlayer.HouseUpgradeLevel}";
        }

        return building.buildingType.Value;
    }

    /// Parsed `(name, variation)` modData pairs, including failures (null), so draw prefixes
    /// don't re-parse the same strings every frame. Drawing is single-threaded.
    private static readonly Dictionary<(string name, string variation), TextureIdentifierWithoutSeason?> ParsedIdentifierCache = [];
    private const int ParsedIdentifierCacheLimit = 4096;

    private static TextureIdentifierWithoutSeason? ParseCached(string name, string variation)
    {
        if (ParsedIdentifierCache.TryGetValue((name, variation), out var cached))
            return cached;

        if (ParsedIdentifierCache.Count >= ParsedIdentifierCacheLimit)
            ParsedIdentifierCache.Clear();

        var parsed = TextureIdentifierWithoutSeason.TryFromString(name, variation);
        ParsedIdentifierCache[(name, variation)] = parsed;
        return parsed;
    }

    /// `Game1.currentLocation` is null on the title screen and while loading.
    private static Season CurrentSeason => Game1.currentLocation?.GetSeason() ?? Game1.season;

    /// What this player has to see this thing with, or null when the game has to draw it
    protected static AlternativeTextureModel? SkinOf(IHaveModData thing) =>
        GetTextureForUse(thing.modData.GetShownName(), thing.modData.GetShownVariation());

    /// Crops keep their skin on the dirt, where the skin of the crop before it can still be
    protected static AlternativeTextureModel? SkinOfCrop(HoeDirt dirt) =>
        dirt.modData.HasShownSkin() ? GetTextureForUse(IPaintable.From(dirt)) : null;

    /// With `forModel`, gives the same pack's texture for that model instead of the one in the name.
    public static AlternativeTextureModel? GetTextureForUse(string? nameMaybe, string? variation, ModelIdentifier? forModel = null)
    {
        if (nameMaybe is not { } name)
            return null;
        if (variation is not { } rawVariationIndex)
            return null;

        if (ParseCached(name, rawVariationIndex) is not { } textureIdentifier || textureIdentifier.IsDefault)
            return null;

        if (forModel is not null)
            textureIdentifier = textureIdentifier with { ForModel = forModel };

        return AlternativeTextures.textureManager.GetTexture(textureIdentifier.WithSeason(CurrentSeason));
    }

    public static AlternativeTextureModel? GetTextureForUse(IPaintable? maybePaintable)
    {
        if (maybePaintable is not { } paintable)
            return null;

        if (paintable.TextureIdentifier is not { } textureIdentifier || textureIdentifier.IsDefault)
            return null;

        return AlternativeTextures.textureManager.GetTexture(textureIdentifier.WithSeason(CurrentSeason));
    }
}
