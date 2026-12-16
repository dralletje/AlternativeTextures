using System;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Buildings;

namespace AlternativeTextures.PatchDrawMod.Patches.Buildings;

internal class ShippingBinPatch : PatchTemplate
{
    private readonly Type _entity = typeof(ShippingBin);

    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(_entity, nameof(ShippingBin.Update), [typeof(GameTime)]),
            prefix: new HarmonyMethod(GetType(), nameof(UpdatePrefix))
        );
        harmony.Patch(
            AccessTools.Method(_entity, nameof(ShippingBin.initLid), null),
            postfix: new HarmonyMethod(GetType(), nameof(InitLidPostfix))
        );
    }

    internal static void UpdatePrefix(
        ShippingBin __instance,
        TemporaryAnimatedSprite ___shippingBinLid,
        Rectangle ___shippingBinLidOpenArea,
        Vector2 ____lidGenerationPosition,
        GameTime time
    )
    {
        if (
            ___shippingBinLid != null
            && SkinOf(__instance) is { } skin
            && (skin.TextureFor(__instance) != ___shippingBinLid.texture || ___shippingBinLid.sourceRectStartingPos != new Vector2(32, 0))
        )
            InitLidPostfix(__instance, ___shippingBinLid, ___shippingBinLidOpenArea, ____lidGenerationPosition);
    }

    internal static void InitLidPostfix(
        ShippingBin __instance,
        TemporaryAnimatedSprite ___shippingBinLid,
        Rectangle ___shippingBinLidOpenArea,
        Vector2 ____lidGenerationPosition
    )
    {
        if (___shippingBinLid == null || SkinOf(__instance) is not { } skin)
            return;

        ___shippingBinLid.texture = skin.TextureFor(__instance);
        ___shippingBinLid.currentParentTileIndex = 0;
        ___shippingBinLid.sourceRect = new Rectangle(32, 0, 30, 25);
        ___shippingBinLid.sourceRectStartingPos = new Vector2(32, 0);
    }
}
