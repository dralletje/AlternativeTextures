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

static class TestHelpers
{
    /// The example pack in `Mods/Examples/[AT] Example Pack`, which `just test-ingame` always installs.
    public const string ExamplePackId = "ExampleAuthor.ExampleAlternativeTexturesPack";

    public static AlternativeTextureModel? ExampleTexture(ModelIdentifier model, int variation) =>
        AlternativeTextures.textureManager.GetTexture(new(ExamplePackId, model, variation, Game1.season));

    public static IContentPack ExamplePack(TestContext ctx) =>
        ctx.Helper.ContentPacks.GetOwned().FirstOrDefault(p => p.Manifest.UniqueID == ExamplePackId)
        ?? throw ctx.Skip($"Content pack {ExamplePackId} isn't installed");

    ///////////////////////////////////////////////////////////////

    /// Warp the player (if needed) and wait until they can move again.
    public static IEnumerable<Wait> WarpTo(GameLocation location, Point tile)
    {
        if (Game1.currentLocation != location)
        {
            Game1.warpFarmer(location.NameOrUniqueName, tile.X, tile.Y, false);
        }
        else
        {
            Game1.player.setTileLocation(new Vector2(tile.X, tile.Y));
        }
        yield return Wait.Until(
            () => Game1.currentLocation == location && !Game1.isWarping && !Game1.IsFading() && Context.IsPlayerFree,
            $"warp to {location.NameOrUniqueName}"
        );
        yield return Wait.Ticks(10);
    }

    public static IEnumerable<Wait> WarpToFarm() => WarpTo(Game1.getFarm(), Game1.getFarm().GetMainFarmHouseEntry() + new Point(0, 2));

    /// A tile near <paramref name="around"/> where an object could be placed.
    public static Vector2 FindFreeTile(TestContext ctx, GameLocation location, Vector2 around)
    {
        for (var radius = 1; radius <= 8; radius++)
        {
            for (var dx = -radius; dx <= radius; dx++)
            {
                for (var dy = -radius; dy <= radius; dy++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != radius)
                        continue;
                    var tile = around + new Vector2(dx, dy);
                    if (
                        location.isTileOnMap(tile)
                        && !location.objects.ContainsKey(tile)
                        && !location.terrainFeatures.ContainsKey(tile)
                        && location.CanItemBePlacedHere(tile)
                    )
                        return tile;
                }
            }
        }
        throw ctx.Skip($"No free tile near {around} in {location.NameOrUniqueName}");
    }

    /// Place an object near the player, removed again when the test ends.
    public static StardewValley.Object PlaceObject(TestContext ctx, string qualifiedItemId)
    {
        var location = Game1.currentLocation;
        var tile = FindFreeTile(ctx, location, Game1.player.Tile);
        var obj = ItemRegistry.Create<StardewValley.Object>(qualifiedItemId);
        obj.TileLocation = tile;
        location.objects.Add(tile, obj);
        ctx.Defer(() => location.objects.Remove(tile));
        return obj;
    }

    /// Temporarily change a game option; restored when the test ends.
    public static void SetOption<T>(TestContext ctx, Func<T> get, Action<T> set, T value)
    {
        var original = get();
        set(value);
        ctx.Defer(() => set(original));
    }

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
