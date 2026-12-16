using AlternativeTextures.Framework;
using HarmonyLib;
using StardewModdingAPI;
using Microsoft.Xna.Framework.Graphics;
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
        harmony.Patch(
            AccessTools.Method(typeof(Tree), nameof(Tree.draw), [typeof(SpriteBatch)]),
            prefix: new HarmonyMethod(GetType(), nameof(DrawPrefix))
        );
    }

    private static string? SkinOf(Tree tree) =>
        tree.modData.GetShownName() is { } name
        && tree.modData.GetShownVariation() is { } variation
        && GetTextureForUse(name, variation) is { } skin
            ? skin.TexturePathFor(tree)
            : null;

    private static bool ChooseTexturePrefix(Tree __instance, ref string __result)
    {
        if (SkinOf(__instance) is not { } skin)
            return true;

        __result = skin;
        return false;
    }

    /// A tree keeps its texture, also when another player changes its skin, or when that has an animation
    private static void DrawPrefix(Tree __instance)
    {
        if (!__instance.texture.IsValueCreated || __instance.TextureName is not { } current)
            return;
        if (SkinOf(__instance) is { } skin ? current != skin : current.StartsWith(AlternativeTextures.TEXTURE_TOKEN_HEADER))
            __instance.resetTexture();
    }
}
