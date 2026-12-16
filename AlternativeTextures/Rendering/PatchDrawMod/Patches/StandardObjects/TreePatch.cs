using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class TreePatch : PatchTemplate
{
    public override void Apply(Harmony harmony)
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

    private static bool ChooseTexturePrefix(Tree __instance, ref string __result)
    {
        if (SkinOf(__instance) is not { } skin)
            return true;

        __result = skin.TexturePathFor(__instance);
        return false;
    }

    /// A tree keeps its texture, also when another player changes its skin, or when that has an animation
    private static void DrawPrefix(Tree __instance)
    {
        if (!__instance.texture.IsValueCreated || __instance.TextureName is not { } current)
            return;
        if (SkinOf(__instance) is { } skin ? current != skin.TexturePathFor(__instance) : current.StartsWith(AlternativeTextures.TEXTURE_TOKEN_HEADER))
            __instance.resetTexture();
    }
}
