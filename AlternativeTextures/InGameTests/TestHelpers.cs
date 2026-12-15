#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SkiaSharp;
using StardewModdingAPI;
using StardewValley;

namespace AlternativeTextures.InGameTests;

static partial class TestHelpers
{
    public static AlternativeTextureModel? ExampleTexture(ModelIdentifier model, int variation) =>
        AlternativeTextures.textureManager.GetTexture(new(ExamplePackId, model, variation, Game1.season));

    public static IContentPack ExamplePack(TestContext ctx) =>
        ctx.Helper.ContentPacks.GetOwned().FirstOrDefault(p => p.Manifest.UniqueID == ExamplePackId)
        ?? throw ctx.Skip($"Content pack {ExamplePackId} isn't installed");

    ///////////////////////////////////////////////////////////////

    /// Counts textures created through the constructors that our code (Renderer, CreateTexture) uses.
    public sealed class TextureCreationCounter : IDisposable
    {
        public static int RenderTargets;
        public static int Textures;

        readonly Harmony harmony = new("PeacefulEnd.AlternativeTextures.InGameTests.TextureCounter");

        public TextureCreationCounter()
        {
            RenderTargets = 0;
            Textures = 0;
            harmony.Patch(
                AccessTools.Constructor(typeof(RenderTarget2D), [typeof(GraphicsDevice), typeof(int), typeof(int)]),
                postfix: new HarmonyMethod(typeof(TextureCreationCounter), nameof(OnRenderTarget))
            );
            harmony.Patch(
                AccessTools.Constructor(typeof(Texture2D), [typeof(GraphicsDevice), typeof(int), typeof(int)]),
                postfix: new HarmonyMethod(typeof(TextureCreationCounter), nameof(OnTexture))
            );
        }

        static void OnRenderTarget() => RenderTargets++;

        static void OnTexture() => Textures++;

        public void Dispose() => harmony.UnpatchAll(harmony.Id);
    }

    ///////////////////////////////////////////////////////////////

    public static SKBitmap LoadPng(string path)
    {
        using var stream = File.OpenRead(path);
        return SKBitmap.Decode(stream) ?? throw new TestFailedException($"Couldn't decode {path}");
    }

    /// Compare a rectangle of a PNG with pixels we loaded, which are RGBA, premultiplied.
    /// Returns a description of the first mismatch, or null when they match (±1 for rounding).
    public static string? ComparePixels(SKBitmap source, SKRectI sourceRect, Func<int, int, Color> actualAt)
    {
        for (var y = 0; y < sourceRect.Height; y++)
        {
            for (var x = 0; x < sourceRect.Width; x++)
            {
                /// GetPixel gives unpremultiplied colors
                var c = source.GetPixel(sourceRect.Left + x, sourceRect.Top + y);
                var expected = new Color(
                    (byte)((c.Red * c.Alpha + 127) / 255),
                    (byte)((c.Green * c.Alpha + 127) / 255),
                    (byte)((c.Blue * c.Alpha + 127) / 255),
                    c.Alpha
                );
                var actual = actualAt(x, y);
                if (
                    Math.Abs(expected.R - actual.R) > 1
                    || Math.Abs(expected.G - actual.G) > 1
                    || Math.Abs(expected.B - actual.B) > 1
                    || Math.Abs(expected.A - actual.A) > 1
                )
                    return $"pixel ({x}, {y}): expected {expected}, got {actual}";
            }
        }
        return null;
    }

    public static Func<int, int, Color> PixelsOf(ImageBytes image) =>
        (x, y) =>
        {
            var i = ((y * image.Width) + x) * 4;
            return new Color(image.Bytes[i], image.Bytes[i + 1], image.Bytes[i + 2], image.Bytes[i + 3]);
        };

    public static Func<int, int, Color> PixelsOf(Texture2D texture)
    {
        var data = new Color[texture.Width * texture.Height];
        texture.GetData(data);
        return (x, y) => data[(y * texture.Width) + x];
    }

    public static Func<int, int, Color> PixelsOf(Texture2D texture, Rectangle rect)
    {
        var data = new Color[rect.Width * rect.Height];
        texture.GetData(0, rect, data, 0, data.Length);
        return (x, y) => data[(y * rect.Width) + x];
    }
}
#endif
