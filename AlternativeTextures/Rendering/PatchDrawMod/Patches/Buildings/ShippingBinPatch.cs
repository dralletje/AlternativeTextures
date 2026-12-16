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

    /// Where the lid is in a skin: to the right of the bin
    private static readonly Vector2 LidInSkin = new(32, 0);

    internal static void UpdatePrefix(ShippingBin __instance, TemporaryAnimatedSprite ___shippingBinLid)
    {
        if (___shippingBinLid is null)
            return;

        var hasSkinNow = ___shippingBinLid.sourceRectStartingPos == LidInSkin;
        var skin = SkinOf(__instance);
        if (hasSkinNow != skin is not null)
            /// The game's own lid, and then InitLidPostfix
            __instance.initLid();
        else if (skin is not null)
            /// Another skin or the next frame of it: the lid can be open
            ___shippingBinLid.texture = skin.TextureFor(__instance);
    }

    internal static void InitLidPostfix(ShippingBin __instance, TemporaryAnimatedSprite ___shippingBinLid)
    {
        if (___shippingBinLid is null || SkinOf(__instance) is not { } skin)
            return;

        ___shippingBinLid.texture = skin.TextureFor(__instance);
        ___shippingBinLid.currentParentTileIndex = 0;
        ___shippingBinLid.sourceRect = new Rectangle((int)LidInSkin.X, (int)LidInSkin.Y, 30, 25);
        ___shippingBinLid.sourceRectStartingPos = LidInSkin;
    }
}
