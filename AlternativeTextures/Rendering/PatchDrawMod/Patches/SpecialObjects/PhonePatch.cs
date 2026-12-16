using System;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Objects;

namespace AlternativeTextures.PatchDrawMod.Patches.SpecialObjects;

internal class PhonePatch : PatchTemplate
{
    private readonly Type _object = typeof(Phone);

    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(
                _object,
                nameof(Phone.draw),
                [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)]
            ),
            prefix: new HarmonyMethod(GetType(), nameof(DrawPrefix))
        );
    }

    private static bool DrawPrefix(Phone __instance, SpriteBatch spriteBatch, int x, int y, float alpha = 1f)
    {
        if (SkinOf(__instance) is not { } skin)
            return true;

        var scaleFactor = __instance.getScale();
        scaleFactor *= 4f;
        var position = Game1.GlobalToLocal(Game1.viewport, new Vector2(x * 64, (y * 64) - 64));
        Rectangle destination = new Rectangle(
            (int)(position.X - (scaleFactor.X / 2f)) + ((__instance.shakeTimer > 0) ? Game1.random.Next(-1, 2) : 0),
            (int)(position.Y - (scaleFactor.Y / 2f)) + ((__instance.shakeTimer > 0) ? Game1.random.Next(-1, 2) : 0),
            (int)(64f + scaleFactor.X),
            (int)(128f + (scaleFactor.Y / 2f))
        );
        var draw_layer = Math.Max(0f, (float)(((y + 1) * 64) - 24) / 10000f) + ((float)x * 1E-05f);
        spriteBatch.Draw(
            skin.TextureFor(__instance),
            destination,
            new Rectangle(0, 0, skin.TextureWidth, skin.TextureHeight),
            Color.White * alpha,
            0f,
            Vector2.Zero,
            SpriteEffects.None,
            draw_layer
        );

        var ringing = Phone.ringingTimer is > 0 and < 600;
        position = Game1.GlobalToLocal(Game1.viewport, new Vector2(x * 64, (y * 64) - 64));
        destination = new Rectangle(
            (int)position.X + ((ringing || __instance.shakeTimer > 0) ? Game1.random.Next(-1, 2) : 0),
            (int)position.Y + ((ringing || __instance.shakeTimer > 0) ? Game1.random.Next(-1, 2) : 0),
            64,
            128
        );
        draw_layer = Math.Max(0f, (float)(((y + 1) * 64) - 20) / 10000f) + ((float)x * 1E-05f);
        spriteBatch.Draw(
            skin.TextureFor(__instance),
            destination,
            new Rectangle(16, 0, 16, 32),
            Color.White * alpha,
            0f,
            Vector2.Zero,
            SpriteEffects.None,
            draw_layer
        );

        return false;
    }
}
