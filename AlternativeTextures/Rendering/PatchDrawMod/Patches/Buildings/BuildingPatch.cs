using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AlternativeTextures.Framework;
using Dral.Sprites;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Buildings;

namespace AlternativeTextures.PatchDrawMod.Patches.Buildings;

internal class BuildingPatch(IModHelper modHelper) : PatchTemplate()
{
    private readonly Type _entity = typeof(Building);
    private const int TRACTOR_GARAGE_ID = -794739;

    internal void Apply(Harmony harmony)
    {
        harmony.Patch(
            AccessTools.Method(_entity, nameof(Building.Update), [typeof(GameTime)]),
            postfix: new HarmonyMethod(GetType(), nameof(UpdatePostfix))
        );
        harmony.Patch(
            AccessTools.Method(_entity, nameof(Building.resetTexture), null),
            prefix: new HarmonyMethod(GetType(), nameof(ResetTexturePrefix))
        );
        harmony.Patch(
            AccessTools.Method(_entity, nameof(Building.getSourceRect), null),
            postfix: new HarmonyMethod(GetType(), nameof(GetSourceRectPostfix))
        );
        harmony.Patch(
            AccessTools.Method(_entity, nameof(Building.draw), [typeof(SpriteBatch)]),
            prefix: new HarmonyMethod(GetType(), nameof(DrawPrefix))
        );
    }

    /// What a building looked like when it made the texture it has now
    private static readonly ConditionalWeakTable<Building, Tuple<string?, string?, int>> madeFor = new();

    private static int FrameOf(Building building) =>
        GetTextureForUse(building.modData.GetShownName(), building.modData.GetShownVariation())?.CurrentFrame(building) ?? 0;

    private static void UpdatePostfix(Building __instance, GameTime time)
    {
        /// Another player changed it, or it has an animation
        if (
            madeFor.TryGetValue(__instance, out var made)
            && (
                made.Item1 != __instance.modData.GetShownName()
                || made.Item2 != __instance.modData.GetShownVariation()
                || made.Item3 != FrameOf(__instance)
            )
        )
            __instance.resetTexture();

        if (
            !__instance.modData.ContainsKey(ModDataKeys.ALTERNATIVE_TEXTURE_NAME)
            || GetTextureForUse(
                __instance.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_NAME),
                __instance.modData.GetValueOrNull(ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION)
            )
                is null
        )
        {
            return;
        }

        var instanceName = string.Concat(
            __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_OWNER],
            ".",
            $"{TextureType.Building}_{GetBuildingName(__instance)}"
        );
        var instanceSeasonName = $"{instanceName}_{Game1.GetSeasonForLocation(Game1.currentLocation)}";

        if (
            !string.Equals(
                __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME],
                instanceName,
                StringComparison.OrdinalIgnoreCase
            )
            && !string.Equals(
                __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME],
                instanceSeasonName,
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME] = String.Concat(
                __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_OWNER],
                ".",
                $"{TextureType.Building}_{GetBuildingName(__instance)}"
            );
            if (
                __instance.modData.ContainsKey(ModDataKeys.ALTERNATIVE_TEXTURE_SEASON)
                && !string.IsNullOrEmpty(__instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_SEASON])
            )
            {
                __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_SEASON] = Game1
                    .GetSeasonForLocation(Game1.currentLocation)
                    .ToString();
                __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME] = String.Concat(
                    __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_NAME],
                    "_",
                    __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_SEASON]
                );

                __instance.resetTexture();
            }
        }
    }

    internal static bool ResetTexturePrefix(Building __instance)
    {
        madeFor.AddOrUpdate(__instance, Tuple.Create(__instance.modData.GetShownName(), __instance.modData.GetShownVariation(), FrameOf(__instance)));

        if (__instance.modData.HasShownSkin())
        {
            var textureModel = GetTextureForUse(
                __instance.modData.GetShownName(),
                __instance.modData.GetShownVariation()
            );
            if (textureModel is null)
            {
                return true;
            }

            var textureVariation = Int32.Parse(__instance.modData.GetShownVariation()!);
            if (textureVariation == -1)
            {
                return true;
            }

            __instance.texture = new Lazy<Texture2D>(
                delegate
                {
                    return GetBuildingTextureWithPaint(__instance, textureModel, textureVariation);
                }
            );
            return false;
        }

        return true;
    }

    private static void GetSourceRectPostfix(Building __instance, ref Rectangle __result)
    {
        if (__instance.modData.HasShownSkin() is false)
        {
            return;
        }

        var textureModel = GetTextureForUse(
                __instance.modData.GetShownName(),
                __instance.modData.GetShownVariation()
            );
        if (textureModel is null)
        {
            return;
        }

        var textureVariation = Int32.Parse(__instance.modData.GetShownVariation()!);
        if (textureVariation == -1)
        {
            return;
        }

        var buildingData = __instance.GetData();
        var xOffset = buildingData is null ? 0 : buildingData.SourceRect.X;
        var yOffset =
            textureModel.GetTextureOffset(textureVariation) + (buildingData is null ? 0 : buildingData.SourceRect.Y);

        // Handle Greenhouse logic
        if (__instance.buildingType.Value == "Greenhouse")
        {
            var farm = Game1.getFarm();
            if (farm is not null && farm.greenhouseUnlocked.Value is false)
            {
                yOffset -= buildingData.SourceRect.Height;
            }
        }

        __result = new Rectangle(xOffset, yOffset, __result.Width, __result.Height);
    }

    /// The mailbox is a layer of the farmhouse, in data that's shared by all of them. So this sets it for each draw, also
    /// back to normal, and whether the farmhouse itself has a skin doesn't matter.
    private static void SetMailboxTexture(Building farmhouse)
    {
        if (
            farmhouse.GetData()?.DrawLayers?.FirstOrDefault(layer => layer.Id == "Default_Mailbox") is not { } layer
            || farmhouse.GetParentLocation() is not { } location
        )
            return;

        var texture =
            location.modData.GetShownName(".Mailbox") is { } name
            && location.modData.GetShownVariation(".Mailbox") is { } variation
            && UniqueTextureIdentifier.TryFromString(name, variation) is { } identifier
                ? AlternativeTextures.textureManager.GetTexture(identifier)
                : null;

        if (texture is not null)
            layer.Texture = texture.TexturePathFor(null);
        /// Only what we put there: another mod can have changed it
        else if (layer.Texture?.StartsWith(AlternativeTextures.TEXTURE_TOKEN_HEADER) is true)
            layer.Texture = "Buildings\\Mailbox";
    }

    internal static bool DrawPrefix(Building __instance, float ___alpha, SpriteBatch b)
    {
        if (__instance.buildingType.Value == "Farmhouse")
            SetMailboxTexture(__instance);

        if (__instance.modData.HasShownSkin() is false)
        {
            return true;
        }

        if (__instance is Stable || __instance.maxOccupants.Value == TRACTOR_GARAGE_ID)
        {
            if (__instance.isMoving || __instance.daysOfConstructionLeft.Value > 0)
            {
                return true;
            }

            var textureModel = GetTextureForUse(
                __instance.modData.GetShownName(),
                __instance.modData.GetShownVariation()
            );
            if (textureModel is null)
            {
                return true;
            }

            var textureVariation = Int32.Parse(__instance.modData.GetShownVariation()!);
            if (textureVariation == -1)
            {
                return true;
            }

            var paintedTexture = BuildingPatch.GetBuildingTextureWithPaint(__instance, textureModel, textureVariation);

            __instance.drawShadow(b);
            b.Draw(
                paintedTexture,
                Game1.GlobalToLocal(
                    Game1.viewport,
                    new Vector2(
                        __instance.tileX.Value * 64,
                        (__instance.tileY.Value * 64) + (__instance.tilesHigh.Value * 64)
                    )
                ),
                paintedTexture.Bounds,
                __instance.color * ___alpha,
                0f,
                new Vector2(0f, __instance.texture.Value.Bounds.Height),
                4f,
                SpriteEffects.None,
                (float)((__instance.tileY.Value + __instance.tilesHigh.Value - 1) * 64) / 10000f
            );

            return false;
        }

        return true;
    }

    /// Snapshot of the (net) paint color values, so we can detect when the paint changed.
    private readonly record struct PaintSnapshot(
        bool Color1Default,
        int Color1Hue,
        int Color1Saturation,
        int Color1Lightness,
        bool Color2Default,
        int Color2Hue,
        int Color2Saturation,
        int Color2Lightness,
        bool Color3Default,
        int Color3Hue,
        int Color3Saturation,
        int Color3Lightness
    )
    {
        public static PaintSnapshot? From(BuildingPaintColor? color) =>
            color is null
                ? null
                : new(
                    color.Color1Default.Value,
                    color.Color1Hue.Value,
                    color.Color1Saturation.Value,
                    color.Color1Lightness.Value,
                    color.Color2Default.Value,
                    color.Color2Hue.Value,
                    color.Color2Saturation.Value,
                    color.Color2Lightness.Value,
                    color.Color3Default.Value,
                    color.Color3Hue.Value,
                    color.Color3Saturation.Value,
                    color.Color3Lightness.Value
                );
    }

    private sealed class PaintedTextureCacheEntry(
        AlternativeTextureModel textureModel,
        int textureVariation,
        Texture2D baseTexture,
        bool canReallyBePainted,
        PaintSnapshot? paint,
        Texture2D texture,
        Texture2D? paintedTexture
    )
    {
        public AlternativeTextureModel TextureModel => textureModel;
        public Texture2D Texture => texture;
        public Texture2D? PaintedTexture => paintedTexture;

        public bool Matches(
            AlternativeTextureModel otherTextureModel,
            int otherTextureVariation,
            Texture2D otherBaseTexture,
            bool otherCanReallyBePainted,
            PaintSnapshot? otherPaint
        ) =>
            ReferenceEquals(textureModel, otherTextureModel)
            && textureVariation == otherTextureVariation
            && ReferenceEquals(baseTexture, otherBaseTexture)
            && canReallyBePainted == otherCanReallyBePainted
            && paint == otherPaint
            && IsUsable(texture)
            && (paintedTexture is null || IsUsable(paintedTexture));

        /// Flatten renders into a RenderTarget2D, whose contents can be lost (e.g. on graphics device reset)
        private static bool IsUsable(Texture2D texture) =>
            !texture.IsDisposed && texture is not RenderTarget2D { IsContentLost: true };
    }

    /// GetBuildingTextureWithPaint is called every frame from DrawPrefix (stables / tractor garages),
    /// and flattening renders to a RenderTarget, so cache the result per building
    /// until the texture, variation or paint color changes. Every frame of an animation has its own.
    private static readonly ConditionalWeakTable<Building, Dictionary<Texture2D, PaintedTextureCacheEntry>> paintedTextureCache = new();

    internal static Texture2D GetBuildingTextureWithPaint(
        Building building,
        AlternativeTextureModel textureModel,
        int textureVariation,
        bool canBePaintedOverride = false
    )
    {
        var yOffset = textureModel.GetTextureOffset(textureVariation);

        var baseTexture = textureModel.TextureFor(building);

        // Handle instances where required paint masks are missing but textureModel.IgnoreBuildingColorMask is false
        var canReallyBePainted =
            (building.CanBePainted() || canBePaintedOverride) && textureModel.IgnoreBuildingColorMask is false;
        var originalTexture = ModHelper.shared.GameContent.Load<Texture2D>(building.textureName());
        if (originalTexture is not null)
        {
            if (canReallyBePainted && baseTexture.Width <= originalTexture.Width)
            {
                canReallyBePainted = false;
            }
        }

        var painted = paintedTextureCache.GetOrCreateValue(building);
        var paint = canReallyBePainted ? PaintSnapshot.From(building.netBuildingPaintColor.Value) : null;

        if (
            painted.TryGetValue(baseTexture, out var cached)
            && cached.Matches(textureModel, textureVariation, baseTexture, canReallyBePainted, paint)
        )
        {
            building.paintedTexture = cached.PaintedTexture;
            return cached.Texture;
        }

        if (painted.Values.Any(other => !ReferenceEquals(other.TextureModel, textureModel)))
            painted.Clear();

        building.paintedTexture = null;

        var textureWidth =
            canReallyBePainted ? baseTexture.Width / 2
            : building is ShippingBin ? textureModel.TextureWidth
            : baseTexture.Width;

        var texture2D = baseTexture.Clip(new(0, yOffset, textureWidth, baseTexture.Height)).Flatten(Game1.graphics.GraphicsDevice);

        if (canReallyBePainted)
        {
            var paintedTexture2D = baseTexture.Clip(new(textureWidth, yOffset, textureWidth, baseTexture.Height)).Flatten(Game1.graphics.GraphicsDevice);

            building.paintedTexture = GetPaintedOverlay(
                building,
                texture2D,
                paintedTexture2D,
                building.netBuildingPaintColor.Value
            );
            paintedTexture2D.Dispose();
            if (building.paintedTexture != null)
            {
                texture2D.Dispose();
                texture2D = building.paintedTexture;
            }
        }

        painted[baseTexture] = new PaintedTextureCacheEntry(
            textureModel,
            textureVariation,
            baseTexture,
            canReallyBePainted,
            paint,
            texture2D,
            building.paintedTexture
        );

        return texture2D;
    }

    internal static Texture2D? GetPaintedOverlay(
        Building building,
        Texture2D base_texture,
        Texture2D paint_mask_texture,
        BuildingPaintColor color
    )
    {
        List<List<int>>? paint_indices = null;
        try
        {
            Color[] mask_pixels = new Color[paint_mask_texture.Width * paint_mask_texture.Height];
            paint_mask_texture.GetData(mask_pixels);
            paint_indices = [];
            for (var j = 0; j < 3; j++)
            {
                paint_indices.Add([]);
            }
            for (var i = 0; i < mask_pixels.Length; i++)
            {
                if (mask_pixels[i] == Color.Red)
                {
                    paint_indices[0].Add(i);
                }
                else if (mask_pixels[i] == Color.Lime)
                {
                    paint_indices[1].Add(i);
                }
                else if (mask_pixels[i] == Color.Blue)
                {
                    paint_indices[2].Add(i);
                }
            }
        }
        catch (Exception)
        {
            return null;
        }

        if (paint_indices == null)
        {
            return null;
        }
        if (color is null || !color.RequiresRecolor())
        {
            return null;
        }
        Color[] painted_pixels = new Color[base_texture.Width * base_texture.Height];
        base_texture.GetData(painted_pixels);
        Texture2D texture2D = new Texture2D(Game1.graphics.GraphicsDevice, base_texture.Width, base_texture.Height);
        if (!color.Color1Default.Value)
        {
            ApplyPaint(0, -100, 0, ref painted_pixels, paint_indices[0]);
            ApplyPaint(
                color.Color1Hue.Value,
                color.Color1Saturation.Value,
                color.Color1Lightness.Value,
                ref painted_pixels,
                paint_indices[0]
            );
        }
        if (!color.Color2Default.Value)
        {
            ApplyPaint(0, -100, 0, ref painted_pixels, paint_indices[1]);
            ApplyPaint(
                color.Color2Hue.Value,
                color.Color2Saturation.Value,
                color.Color2Lightness.Value,
                ref painted_pixels,
                paint_indices[1]
            );
        }
        if (!color.Color3Default.Value)
        {
            ApplyPaint(0, -100, 0, ref painted_pixels, paint_indices[2]);
            ApplyPaint(
                color.Color3Hue.Value,
                color.Color3Saturation.Value,
                color.Color3Lightness.Value,
                ref painted_pixels,
                paint_indices[2]
            );
        }

        texture2D.SetData(painted_pixels);
        return texture2D;
    }

    private static void ApplyPaint(int h_shift, int s_shift, int l_shift, ref Color[] pixels, List<int> indices)
    {
        foreach (var index in indices)
        {
            var color = pixels[index];
            Utility.RGBtoHSL(color.R, color.G, color.B, out var h, out var s, out var i);
            h += (double)h_shift;
            s += (double)s_shift / 100.0;
            i += (double)l_shift / 100.0;
            while (h > 360.0)
            {
                h -= 360.0;
            }
            for (; h < 0.0; h += 360.0) { }
            if (s < 0.0)
            {
                s = 0.0;
            }
            if (s > 1.0)
            {
                s = 1.0;
            }
            if (i < 0.0)
            {
                i = 0.0;
            }
            if (i > 1.0)
            {
                i = 1.0;
            }
            Utility.HSLtoRGB(h, s, i, out var r, out var g, out var b);
            color.R = (byte)r;
            color.G = (byte)g;
            color.B = (byte)b;
            pixels[index] = color;
        }
    }
}
