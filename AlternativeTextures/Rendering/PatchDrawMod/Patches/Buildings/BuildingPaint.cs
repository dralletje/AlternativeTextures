using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AlternativeTextures.Framework;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Buildings;

namespace AlternativeTextures.PatchDrawMod.Patches.Buildings;

/// The colors from Robin, on a building with a skin. The right half of the skin's image is then the mask: what's red, green
/// and blue in there gets the first, second and third color.
static class BuildingPaint
{
    readonly record struct Shift(bool IsDefault, int Hue, int Saturation, int Lightness);

    readonly record struct Colors(Shift Red, Shift Green, Shift Blue)
    {
        public static Colors? From(BuildingPaintColor? color) =>
            color is null || !color.RequiresRecolor()
                ? null
                : new(
                    new(color.Color1Default.Value, color.Color1Hue.Value, color.Color1Saturation.Value, color.Color1Lightness.Value),
                    new(color.Color2Default.Value, color.Color2Hue.Value, color.Color2Saturation.Value, color.Color2Lightness.Value),
                    new(color.Color3Default.Value, color.Color3Hue.Value, color.Color3Saturation.Value, color.Color3Lightness.Value)
                );
    }

    /// `Painted` is the same texture as `Texture`, or null when it has no paint
    sealed record Made(AlternativeTextureModel Skin, bool HasMask, Colors? Colors, Texture2D Texture, Texture2D? Painted)
    {
        /// Flatten renders into a RenderTarget2D, whose contents can be lost (e.g. on graphics device reset)
        public bool IsUsable => !Texture.IsDisposed && Texture is not RenderTarget2D { IsContentLost: true };
    }

    /// Asked for every frame of an animation, and flattening renders to a RenderTarget. So this keeps them for each building, by
    /// the skin's own texture: every frame of an animation has another one.
    static readonly ConditionalWeakTable<Building, Dictionary<Texture2D, Made>> made = [];

    /// The skin of a building with its paint, without the mask. Also sets `building.paintedTexture`.
    public static Texture2D TextureFor(Building building, AlternativeTextureModel skin)
    {
        var image = skin.TextureFor(building);
        var hasMask = HasMask(building, skin, image);
        var colors = hasMask ? Colors.From(building.netBuildingPaintColor.Value) : null;

        var ofBuilding = made.GetOrCreateValue(building);
        if (
            !ofBuilding.TryGetValue(image, out var current)
            || current.Skin != (object)skin
            || current.HasMask != hasMask
            || current.Colors != colors
            || !current.IsUsable
        )
        {
            if (ofBuilding.Values.Any(other => other.Skin != (object)skin))
                ofBuilding.Clear();
            ofBuilding[image] = current = Make(building, skin, image, hasMask, colors);
        }

        building.paintedTexture = current.Painted;
        return current.Texture;
    }

    /// A pack can forget the mask, without saying so in its `IgnoreBuildingColorMask`
    static bool HasMask(Building building, AlternativeTextureModel skin, Texture2D image) =>
        building.CanBePainted()
        && !skin.IgnoreBuildingColorMask
        && image.Width > ModHelper.shared.GameContent.Load<Texture2D>(building.textureName()).Width;

    static Made Make(Building building, AlternativeTextureModel skin, Texture2D image, bool hasMask, Colors? colors)
    {
        var width =
            hasMask ? image.Width / 2
            : building is ShippingBin ? skin.TextureWidth
            : image.Width;

        Texture2D Cut(int x) => image.Clip(new(x, 0, width, image.Height)).Flatten(Game1.graphics.GraphicsDevice);

        var look = Cut(0);
        if (colors is not { } paint)
            return new(skin, hasMask, colors, look, null);

        using (look)
        using (var mask = Cut(width))
        {
            var painted = Paint(look, mask, paint);
            return new(skin, hasMask, colors, painted, painted);
        }
    }

    static Texture2D Paint(Texture2D look, Texture2D mask, Colors colors)
    {
        var pixels = new Color[look.Width * look.Height];
        var maskPixels = new Color[pixels.Length];
        look.GetData(pixels);
        mask.GetData(maskPixels);

        for (var i = 0; i < pixels.Length; i++)
        {
            var part = maskPixels[i];
            Shift? shift =
                part == Color.Red ? colors.Red
                : part == Color.Lime ? colors.Green
                : part == Color.Blue ? colors.Blue
                : null;
            /// First makes it gray, like the game does
            if (shift is { IsDefault: false } color)
                pixels[i] = Change(Change(pixels[i], new(false, 0, -100, 0)), color);
        }

        var painted = new Texture2D(Game1.graphics.GraphicsDevice, look.Width, look.Height);
        painted.SetData(pixels);
        return painted;
    }

    static Color Change(Color color, Shift shift)
    {
        Utility.RGBtoHSL(color.R, color.G, color.B, out var hue, out var saturation, out var lightness);
        hue = (hue + shift.Hue) % 360;
        Utility.HSLtoRGB(
            hue < 0 ? hue + 360 : hue,
            System.Math.Clamp(saturation + (shift.Saturation / 100.0), 0, 1),
            System.Math.Clamp(lightness + (shift.Lightness / 100.0), 0, 1),
            out var red,
            out var green,
            out var blue
        );
        return new((byte)red, (byte)green, (byte)blue, color.A);
    }
}
