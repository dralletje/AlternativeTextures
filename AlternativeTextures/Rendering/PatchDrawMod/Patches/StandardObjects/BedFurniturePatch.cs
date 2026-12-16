using System;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Netcode;
using StardewValley;
using StardewValley.Objects;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class BedFurniturePatch : PatchTemplate
{
    private readonly Type _object = typeof(BedFurniture);

    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(
                _object,
                nameof(BedFurniture.draw),
                [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)]
            ),
            prefix: new HarmonyMethod(GetType(), nameof(DrawPrefix))
        );
    }

    private static bool DrawPrefix(
        BedFurniture __instance,
        NetVector2 ___drawPosition,
        SpriteBatch spriteBatch,
        int x,
        int y,
        float alpha = 1f
    )
    {
        /// In the player's hand, it's drawn like any other furniture: the game gets to FurniturePatch by itself
        if (!Furniture.isDrawingLocationFurniture || __instance.isTemporarilyInvisible || SkinOf(__instance) is not { } skin)
            return true;

        var sourceRect = __instance.sourceRect.Value;
        sourceRect.X -= __instance.defaultSourceRect.X;
        sourceRect.Y = 0;

        spriteBatch.Draw(
            skin.TextureFor(__instance),
            Game1.GlobalToLocal(
                Game1.viewport,
                ___drawPosition.Value
                    + (
                        (__instance.shakeTimer > 0)
                            ? new Vector2(Game1.random.Next(-1, 2), Game1.random.Next(-1, 2))
                            : Vector2.Zero
                    )
            ),
            sourceRect,
            Color.White * alpha,
            0f,
            Vector2.Zero,
            4f,
            __instance.Flipped ? SpriteEffects.FlipHorizontally : SpriteEffects.None,
            (float)(__instance.boundingBox.Value.Top + 1) / 10000f
        );
        sourceRect.X += sourceRect.Width;
        spriteBatch.Draw(
            skin.TextureFor(__instance),
            Game1.GlobalToLocal(
                Game1.viewport,
                ___drawPosition.Value
                    + (
                        (__instance.shakeTimer > 0)
                            ? new Vector2(Game1.random.Next(-1, 2), Game1.random.Next(-1, 2))
                            : Vector2.Zero
                    )
            ),
            sourceRect,
            Color.White * alpha,
            0f,
            Vector2.Zero,
            4f,
            __instance.Flipped ? SpriteEffects.FlipHorizontally : SpriteEffects.None,
            (float)(__instance.boundingBox.Value.Bottom - 1) / 10000f
        );

        return false;
    }
}
