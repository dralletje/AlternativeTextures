using System;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.GameData.GiantCrops;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class GiantCropPatch : PatchTemplate
{
    private readonly Type _object = typeof(GiantCrop);

    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(_object, nameof(GiantCrop.draw), [typeof(SpriteBatch)]),
            prefix: new HarmonyMethod(GetType(), nameof(DrawPrefix))
        );
    }

    [HarmonyBefore(["spacechase0.JsonAssets", "spacechase0.MoreGiantCrops"])]
    private static bool DrawPrefix(GiantCrop __instance, float ___shakeTimer, SpriteBatch spriteBatch)
    {
        if (SkinOf(__instance) is not { } skin)
            return true;

        var tileLocation = __instance.Tile;

        spriteBatch.Draw(
            skin.TextureFor(__instance),
            Game1.GlobalToLocal(
                Game1.viewport,
                (tileLocation * 64f)
                    - new Vector2(
                        (___shakeTimer > 0f) ? ((float)Math.Sin(Math.PI * 2.0 / (double)___shakeTimer) * 2f) : 0f,
                        64f
                    )
            ),
            new Rectangle(0, 0, 48, 63),
            Color.White,
            0f,
            Vector2.Zero,
            4f,
            SpriteEffects.None,
            (tileLocation.Y + 2f) * 64f / 10000f
        );

        return false;
    }
}
