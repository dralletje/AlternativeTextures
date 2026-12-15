using System;
using AlternativeTextures.Framework;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;

namespace AlternativeTextures.PatchDrawMod.Patches.GameLocations;

internal class GameLocationPatch(IModHelper modHelper) : PatchTemplate()
{
    private readonly Type _object = typeof(GameLocation);

    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(_object, nameof(GameLocation.seasonUpdate), [typeof(bool)]),
            postfix: new HarmonyMethod(GetType(), nameof(SeasonUpdatePostfix))
        );
    }

    internal static void SeasonUpdatePostfix(GameLocation __instance, bool onLoad = false)
    {
        /// Can this even happen??
        if (__instance is null)
            return;

        var season = __instance.GetSeason();

        if (__instance.objects is not null)
        {
            foreach (var obj in __instance.objects.Values)
            {
                if (
                    obj.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_NAME) is { } textureName
                    && obj.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION) is { } variation
                    && UniqueTextureIdentifier.TryFromString(textureName, variation) is { } textureIdentifier
                )
                {
                    if (textureIdentifier.Season != season)
                    {
                        obj.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME] = textureIdentifier
                            .WithoutSeason.WithSeason(season)
                            .LegacyId;
                    }
                }
            }
        }

        if (__instance.characters is not null)
        {
            foreach (var character in __instance.characters)
            {
                if (
                    character.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_NAME) is { } textureName
                    && character.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION) is { } variation
                    && UniqueTextureIdentifier.TryFromString(textureName, variation) is { } textureIdentifier
                )
                {
                    if (textureIdentifier.Season != season)
                    {
                        character.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME] = textureIdentifier
                            .WithoutSeason.WithSeason(season)
                            .LegacyId;
                    }
                }
            }
        }

        if (__instance.animals is not null)
        {
            foreach (var animal in __instance.animals.Values)
            {
                if (
                    animal.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_NAME) is { } textureName
                    && animal.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION) is { } variation
                    && UniqueTextureIdentifier.TryFromString(textureName, variation) is { } textureIdentifier
                )
                {
                    if (textureIdentifier.Season != season)
                    {
                        animal.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME] = textureIdentifier
                            .WithoutSeason.WithSeason(season)
                            .LegacyId;
                    }
                }
            }
        }

        /// Extra scope so I can use textureIdentifier name
        {
            if (
                __instance.IsBuildableLocation()
                && __instance.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_NAME) is { } textureName
                && __instance.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION) is { } variation
                && UniqueTextureIdentifier.TryFromString(textureName, variation) is { } textureIdentifier
            )
            {
                if (textureIdentifier.Season != season)
                {
                    __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME] = textureIdentifier
                        .WithoutSeason.WithSeason(season)
                        .LegacyId;
                }
            }
        }
    }
}
