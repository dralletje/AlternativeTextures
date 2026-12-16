using System;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class ResourceClumpPatch : PatchTemplate
{
    private readonly Type _object = typeof(ResourceClump);

    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(_object, nameof(ResourceClump.draw), [typeof(SpriteBatch)]),
            prefix: new HarmonyMethod(GetType(), nameof(DrawPrefix))
        );
    }

    private static bool DrawPrefix(ResourceClump __instance, float ___shakeTimer, SpriteBatch spriteBatch)
    {
        if (SkinOf(__instance) is not { } skin)
            return true;

        var position = __instance.Tile * 64f;
        if (___shakeTimer > 0f)
        {
            position.X += (float)Math.Sin(Math.PI * 2.0 / (double)___shakeTimer) * 4f;
        }

        Rectangle sourceRect = new Rectangle(0, 0, __instance.width.Value * 16, __instance.height.Value * 16);

        spriteBatch.Draw(
            skin.TextureFor(__instance),
            Game1.GlobalToLocal(Game1.viewport, position),
            sourceRect,
            Color.White,
            0f,
            Vector2.Zero,
            4f,
            SpriteEffects.None,
            ((__instance.Tile.Y + 1f) * 64f / 10000f) + (__instance.Tile.X / 100000f)
        );

        return false;
    }
}
