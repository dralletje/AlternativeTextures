using AlternativeTextures.Framework;
using HarmonyLib;
using StardewModdingAPI;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class TreePatch(IModHelper modHelper) : PatchTemplate()
{
    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(Tree), "ChooseTexture", []),
            prefix: new HarmonyMethod(GetType(), nameof(ChooseTexturePrefix))
        );
    }

    private static bool ChooseTexturePrefix(Tree __instance, ref string __result)
    {
        if (
            __instance.modData.GetShownName() is not { } textureName
            || __instance.modData.GetShownVariation() is not { } variationName
            || GetTextureForUse(textureName, variationName) is not { } textureModel
        )
            return true;

        __result = textureModel.TexturePath;
        return false;
    }
}
