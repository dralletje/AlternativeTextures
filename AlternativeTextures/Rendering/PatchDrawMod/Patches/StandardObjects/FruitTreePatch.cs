using System;
using System.Collections.Generic;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Netcode;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class FruitTreePatch : PatchTemplate
{
    private readonly Type _object = typeof(FruitTree);

    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(_object, nameof(FruitTree.draw), [typeof(SpriteBatch)]),
            prefix: new HarmonyMethod(GetType(), nameof(DrawPrefix))
        );
    }

    private static bool DrawPrefix(
        FruitTree __instance,
        float ___shakeRotation,
        float ___shakeTimer,
        float ___alpha,
        List<Leaf> ___leaves,
        NetBool ___falling,
        SpriteBatch spriteBatch
    )
    {
        if (SkinOf(__instance) is not { } skin)
            return true;

        var tileLocation = __instance.Tile;

        var season = Game1.GetSeasonForLocation(__instance.Location).ToString();
        if (__instance.GreenHouseTileTree)
        {
            spriteBatch.Draw(
                Game1.mouseCursors,
                Game1.GlobalToLocal(Game1.viewport, new Vector2(tileLocation.X * 64f, tileLocation.Y * 64f)),
                new Rectangle(669, 1957, 16, 16),
                Color.White,
                0f,
                Vector2.Zero,
                4f,
                SpriteEffects.None,
                1E-08f
            );
        }

        if (__instance.growthStage.Value < 4)
        {
            var positionOffset =
                new Vector2(
                    (float)
                        Math.Max(
                            -8.0,
                            Math.Min(64.0, Math.Sin((double)(tileLocation.X * 200f) / (Math.PI * 2.0)) * -16.0)
                        ),
                    (float)
                        Math.Max(
                            -8.0,
                            Math.Min(64.0, Math.Sin((double)(tileLocation.X * 200f) / (Math.PI * 2.0)) * -16.0)
                        )
                ) / 2f;
            var sourceRect = Rectangle.Empty;
            sourceRect = __instance.growthStage.Value switch
            {
                0 => new Rectangle(0, 0, 48, 80),
                1 => new Rectangle(48, 0, 48, 80),
                2 => new Rectangle(96, 0, 48, 80),
                _ => new Rectangle(144, 0, 48, 80),
            };
            spriteBatch.Draw(
                skin.TextureFor(__instance),
                Game1.GlobalToLocal(
                    Game1.viewport,
                    new Vector2(
                        (tileLocation.X * 64f) + 32f + positionOffset.X,
                        (tileLocation.Y * 64f) - (float)sourceRect.Height + 128f + positionOffset.Y
                    )
                ),
                sourceRect,
                Color.White,
                ___shakeRotation,
                new Vector2(24f, 80f),
                4f,
                __instance.flipped.Value ? SpriteEffects.FlipHorizontally : SpriteEffects.None,
                (__instance.getBoundingBox().Bottom / 10000f) - (tileLocation.X / 1000000f)
            );
        }
        else
        {
            var boundingBox = __instance.getBoundingBox();
            if (!__instance.stump.Value || ___falling.Value)
            {
                var ignoreSeason = __instance.IgnoresSeasonsHere();
                if (!___falling.Value)
                {
                    spriteBatch.Draw(
                        skin.TextureFor(__instance),
                        Game1.GlobalToLocal(
                            Game1.viewport,
                            new Vector2((tileLocation.X * 64f) + 32f, (tileLocation.Y * 64f) + 64f)
                        ),
                        new Rectangle(
                            (12 + ((ignoreSeason ? 1 : Utility.getSeasonNumber(season)) * 3)) * 16,
                            64,
                            48,
                            16
                        ),
                        (__instance.struckByLightningCountdown.Value > 0)
                            ? (Color.Gray * ___alpha)
                            : (Color.White * ___alpha),
                        0f,
                        new Vector2(24f, 16f),
                        4f,
                        __instance.flipped.Value ? SpriteEffects.FlipHorizontally : SpriteEffects.None,
                        1E-07f
                    );
                }
                spriteBatch.Draw(
                    skin.TextureFor(__instance),
                    Game1.GlobalToLocal(
                        Game1.viewport,
                        new Vector2((tileLocation.X * 64f) + 32f, (tileLocation.Y * 64f) + 64f)
                    ),
                    new Rectangle(
                        (12 + ((ignoreSeason ? 1 : Utility.getSeasonNumber(season)) * 3)) * 16,
                        0,
                        48,
                        64
                    ),
                    (__instance.struckByLightningCountdown.Value > 0)
                        ? (Color.Gray * ___alpha)
                        : (Color.White * ___alpha),
                    ___shakeRotation,
                    new Vector2(24f, 80f),
                    4f,
                    __instance.flipped.Value ? SpriteEffects.FlipHorizontally : SpriteEffects.None,
                    (boundingBox.Bottom / 10000f) + 0.001f - (tileLocation.X / 1000000f)
                );
            }
            if (__instance.health.Value >= 1f || (!___falling.Value && __instance.health.Value > -99f))
            {
                spriteBatch.Draw(
                    skin.TextureFor(__instance),
                    Game1.GlobalToLocal(
                        Game1.viewport,
                        new Vector2(
                            (tileLocation.X * 64f)
                                + 32f
                                + (
                                    (___shakeTimer > 0f)
                                        ? ((float)Math.Sin(Math.PI * 2.0 / (double)___shakeTimer) * 2f)
                                        : 0f
                                ),
                            (tileLocation.Y * 64f) + 64f
                        )
                    ),
                    new Rectangle(384, 48, 48, 32),
                    (__instance.struckByLightningCountdown.Value > 0)
                        ? (Color.Gray * ___alpha)
                        : (Color.White * ___alpha),
                    0f,
                    new Vector2(24f, 32f),
                    4f,
                    __instance.flipped.Value ? SpriteEffects.FlipHorizontally : SpriteEffects.None,
                    (__instance.stump.Value && !___falling.Value)
                        ? (boundingBox.Bottom / 10000f)
                        : ((boundingBox.Bottom / 10000f) - 0.001f - (tileLocation.X / 1000000f))
                );
            }
            for (var i = 0; i < __instance.fruit.Count; i++)
            {
                var obj =
                    (__instance.struckByLightningCountdown.Value > 0)
                        ? ItemRegistry.GetDataOrErrorItem("(O)382")
                        : ItemRegistry.GetDataOrErrorItem(__instance.fruit[i].QualifiedItemId);
                var texture = obj.GetTexture();
                var sourceRect = obj.GetSourceRect();
                switch (i)
                {
                    case 0:
                        spriteBatch.Draw(
                            texture,
                            Game1.GlobalToLocal(
                                Game1.viewport,
                                new Vector2(
                                    (tileLocation.X * 64f) - 64f + (tileLocation.X * 200f % 64f / 2f),
                                    (tileLocation.Y * 64f) - 192f - (tileLocation.X % 64f / 3f)
                                )
                            ),
                            sourceRect,
                            Color.White,
                            0f,
                            Vector2.Zero,
                            4f,
                            SpriteEffects.None,
                            ((float)boundingBox.Bottom / 10000f) + 0.002f - (tileLocation.X / 1000000f)
                        );
                        break;
                    case 1:
                        spriteBatch.Draw(
                            texture,
                            Game1.GlobalToLocal(
                                Game1.viewport,
                                new Vector2(
                                    (tileLocation.X * 64f) + 32f,
                                    (tileLocation.Y * 64f) - 256f + (tileLocation.X * 232f % 64f / 3f)
                                )
                            ),
                            sourceRect,
                            Color.White,
                            0f,
                            Vector2.Zero,
                            4f,
                            SpriteEffects.None,
                            ((float)boundingBox.Bottom / 10000f) + 0.002f - (tileLocation.X / 1000000f)
                        );
                        break;
                    case 2:
                        spriteBatch.Draw(
                            texture,
                            Game1.GlobalToLocal(
                                Game1.viewport,
                                new Vector2(
                                    (tileLocation.X * 64f) + (tileLocation.X * 200f % 64f / 3f),
                                    (tileLocation.Y * 64f) - 160f + (tileLocation.X * 200f % 64f / 3f)
                                )
                            ),
                            sourceRect,
                            Color.White,
                            0f,
                            Vector2.Zero,
                            4f,
                            SpriteEffects.FlipHorizontally,
                            ((float)boundingBox.Bottom / 10000f) + 0.002f - (tileLocation.X / 1000000f)
                        );
                        break;
                }
            }
        }
        foreach (var j in ___leaves)
        {
            spriteBatch.Draw(
                skin.TextureFor(__instance),
                Game1.GlobalToLocal(Game1.viewport, j.position),
                new Rectangle((24 + Utility.getSeasonNumber(season)) * 16, 0, 8, 8),
                Color.White,
                j.rotation,
                Vector2.Zero,
                4f,
                SpriteEffects.None,
                (__instance.getBoundingBox().Bottom / 10000f) + 0.01f
            );
        }

        return false;
    }
}
