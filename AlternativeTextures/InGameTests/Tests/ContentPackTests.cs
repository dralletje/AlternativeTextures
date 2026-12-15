#if INGAME_TESTS
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AlternativeTextures.ContentPackLoaderMod;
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
            new("ContentPacks: two files for one item are both loaded, the last one first", TwoFilesForOneItem),
            new("ContentPacks: craftables for the artifact spot become artifact spots, by name and by id", ArtifactSpots),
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

    static IEnumerable<Wait> ArtifactSpots(TestContext ctx)
    {
        var pack = ExamplePack(ctx);
        var root = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        ctx.Defer(() => Directory.Delete(root, recursive: true));
        foreach (var (folder, target) in new[] { ("Name", "\"ItemName\": \"Artifact Spot\""), ("Id", "\"ItemId\": \"590\"") })
        {
            var directory = Directory.CreateDirectory(Path.Combine(root, "Textures", folder)).FullName;
            File.Copy(Path.Combine(pack.DirectoryPath, "Textures", "Outliers", "ArtifactSpot", "texture.png"), Path.Combine(directory, "texture.png"));
            File.WriteAllText(
                Path.Combine(directory, "texture.json"),
                $$"""{ {{target}}, "Type": "Craftable", "TextureWidth": 16, "TextureHeight": 16, "Variations": 1 }"""
            );
        }
        var models = ContentPackLoaderAsync.LoadPackContents(root, pack.Manifest).Select(x => x.ForModel).Distinct().ToList();
        ctx.Equal(2, models.Count, "Models");
        ctx.True(models.All(x => x.Type is TextureType.ArtifactSpot), $"All are artifact spots: {string.Join(", ", models)}");
        yield break;
    }

    /// `Gate1` and `Gate2` both have two variations of 48 x 224
    static IEnumerable<Wait> TwoFilesForOneItem(TestContext ctx)
    {
        var folder = Path.Combine(ExamplePack(ctx).DirectoryPath, "Textures", "Craftables", "Gate Examples");
        var gate = TextureType.Craftable.WithName("Gate");
        foreach (var (file, firstVariation) in new[] { ("Gate2", 0), ("Gate1", 2) })
        {
            using var png = LoadPng(Path.Combine(folder, file, "texture.png"));
            for (var index = 0; index < 2; index++)
            {
                var model = ctx.NotNull(ExampleTexture(gate, firstVariation + index), $"Gate variation {firstVariation + index}");
                var rect = new SKRectI(0, index * 224, png.Width, (index + 1) * 224);
                ctx.Null(ComparePixels(png, rect, PixelsOf(model.TextureRaw)), $"Pixels of {file} {index}");
            }
        }
        ctx.Null(ExampleTexture(gate, 4), "A fifth gate");

        /// For all seasons, but the pack also has one just for spring
        var fences = AlternativeTextures.textureManager.GetAllTextures().Where(x => x.Owner == ExamplePackId && x.ForModel == TextureType.Craftable.WithName("Wood Fence")).ToList();
        ctx.Equal(2, fences.Count(x => x.Season is StardewValley.Season.Spring), "Wood fences in spring");
        ctx.Equal(3, fences.Count(x => x.Season is StardewValley.Season.Summer), "Wood fences in summer");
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
