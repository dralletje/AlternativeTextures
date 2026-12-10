#if INGAME_TESTS
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AlternativeTextures.Framework;
using SkiaSharp;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTextures.InGameTests.Tests;

/// Content packs were loaded at launch; these check what ended up in the TextureManager.
static class ContentPackTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("ContentPacks: every installed pack contributed textures", EveryPackContributed),
            new("ContentPacks: single-file texture matches its PNG", SingleFilePixels),
            new("ContentPacks: split-file textures match their PNGs (no red/blue swap)", SplitFilePixels),
            new("ContentPacks: wallpaper/floor variants are one cell, cut from the right spot", DecorationCells),
        ];

    static IEnumerable<Wait> EveryPackContributed(TestContext ctx)
    {
        var textures = AlternativeTextures.textureManager.GetAllTextures().ToList();
        ctx.Note($"{textures.Count} texture models loaded");

        var empty = new List<string>();
        foreach (var pack in ctx.Helper.ContentPacks.GetOwned())
        {
            var count = textures.Count(t => t.Owner == pack.Manifest.UniqueID);
            ctx.Note($"{pack.Manifest.Name}: {count}");
            if (count == 0 && Directory.Exists(Path.Combine(pack.DirectoryPath, "Textures")))
                empty.Add(pack.Manifest.Name);
        }
        ctx.True(empty.Count == 0, $"Packs with a Textures folder but no loaded textures: {string.Join(", ", empty)}");
        yield break;
    }

    /// `Craftables/Furnace/texture.png` is 32 x 64: two variations of 32 x 32 stacked vertically.
    static IEnumerable<Wait> SingleFilePixels(TestContext ctx)
    {
        var pack = ExamplePack(ctx);
        using var png = LoadPng(Path.Combine(pack.DirectoryPath, "Textures", "Craftables", "Furnace", "texture.png"));
        var height = 32;

        for (var variation = 0; variation < png.Height / height; variation++)
        {
            var model = ctx.NotNull(
                ExampleTexture(TextureType.Craftable.WithName("Furnace"), variation),
                $"Furnace variation {variation}"
            );
            var rect = new SKRectI(0, variation * height, png.Width, (variation + 1) * height);

            ctx.Equal((png.Width, height), (model.TextureRaw.Width, model.TextureRaw.Height), $"Size of variation {variation}");
            ctx.Null(ComparePixels(png, rect, PixelsOf(model.TextureRaw)), $"CPU pixels of variation {variation}");
            ctx.Null(ComparePixels(png, rect, PixelsOf(model.Texture)), $"GPU pixels of variation {variation}");
        }
        yield break;
    }

    /// `Craftables/Chest/texture_0.png` and `texture_1.png` are one variation each.
    static IEnumerable<Wait> SplitFilePixels(TestContext ctx)
    {
        var pack = ExamplePack(ctx);
        for (var variation = 0; variation <= 1; variation++)
        {
            using var png = LoadPng(Path.Combine(pack.DirectoryPath, "Textures", "Craftables", "Chest", $"texture_{variation}.png"));
            var model = ctx.NotNull(ExampleTexture(TextureType.Craftable.WithName("Chest"), variation), $"Chest variation {variation}");
            var rect = new SKRectI(0, 0, png.Width, png.Height);

            ctx.Equal((png.Width, png.Height), (model.TextureRaw.Width, model.TextureRaw.Height), $"Size of variation {variation}");
            ctx.Null(ComparePixels(png, rect, PixelsOf(model.TextureRaw)), $"CPU pixels of variation {variation}");
            ctx.Null(ComparePixels(png, rect, PixelsOf(model.Texture)), $"GPU pixels of variation {variation}");
        }
        yield break;
    }

    /// Decoration sheets are 256 wide; each 16 x 48 wallpaper / 32 x 32 floor cell becomes its own variation,
    /// copied to the top-left of a 256 x cellHeight canvas (that's all the game reads for index 0).
    static IEnumerable<Wait> DecorationCells(TestContext ctx)
    {
        var pack = ExamplePack(ctx);
        var checkedAny = false;

        foreach (var (model, folder, cellWidth, cellHeight) in new[]
        {
            (ModelIdentifier.Wallpaper, Path.Combine("Wallpapers", "WoodWall"), 16, 48),
            (ModelIdentifier.Floor, Path.Combine("Floors", "WoodFloor"), 32, 32),
        })
        {
            var path = Path.Combine(pack.DirectoryPath, "Textures", folder, "texture.png");
            if (!File.Exists(path))
                continue;
            using var png = LoadPng(path);
            var perRow = 256 / cellWidth;

            for (var variation = 0; variation < 2; variation++)
            {
                if (ExampleTexture(model, variation) is not { } texture)
                    continue;
                checkedAny = true;

                ctx.Equal((256, cellHeight), (texture.TextureRaw.Width, texture.TextureRaw.Height), $"{model} {variation} canvas size");

                var left = variation % perRow * cellWidth;
                var top = variation / perRow * cellHeight;
                var rect = new SKRectI(left, top, left + cellWidth, top + cellHeight);
                ctx.Null(ComparePixels(png, rect, PixelsOf(texture.TextureRaw)), $"{model} {variation} cell pixels");
            }
        }

        if (!checkedAny)
            throw ctx.Skip("No wallpaper/floor textures from the example pack were loaded");
        yield break;
    }
}
#endif
