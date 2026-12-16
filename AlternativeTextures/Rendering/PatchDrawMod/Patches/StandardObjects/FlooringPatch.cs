using System;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.GameData.FloorsAndPaths;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class FlooringPatch : PatchTemplate
{
    private readonly Type _object = typeof(Flooring);

    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(typeof(Flooring), nameof(Flooring.GetData), []),
            postfix: new HarmonyMethod(GetType(), nameof(GetDataPostfix))
        );
    }

    private static void GetDataPostfix(Flooring __instance, ref FloorPathData __result)
    {
        if (SkinOf(__instance) is { } skin)
        {
            /// All at the same moment: each tile is a part of one floor
            var path = skin.TexturePathFor(null);
            var data = new FloorPathData
            {
                Id = __result.Id,
                ItemId = __result.ItemId,

                Texture = path,
                Corner = new Point(0, 0),
                WinterTexture = path,
                WinterCorner = new Point(0, 0),

                PlacementSound = __result.PlacementSound,
                RemovalSound = __result.RemovalSound,
                RemovalDebrisType = __result.RemovalDebrisType,
                FootstepSound = __result.FootstepSound,
                ConnectType = __result.ConnectType,
                ShadowType = __result.ShadowType,
                CornerSize = __result.CornerSize,
                FarmSpeedBuff = __result.FarmSpeedBuff,
            };
            __instance.floorTexture = null;
            __instance.floorTextureWinter = null;
            __result = data;
        }
    }
}
