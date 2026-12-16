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
            new("ContentPacks: portraits and other extra images belong to one variation, split up like the skins", ExtraImages),
            new("ContentPacks: variation -1 is the game's own look, and takes no image", OwnLookOfTheGame),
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

    static IEnumerable<Wait> ExtraImages(TestContext ctx)
    {
        var root = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        ctx.Defer(() => Directory.Delete(root, recursive: true));

        /// Each color is as high as one variation
        void Write(string path, int width, int height, params SKColor[] colors)
        {
            using var bitmap = new SKBitmap(width, height * colors.Length);
            using (var canvas = new SKCanvas(bitmap))
                for (var index = 0; index < colors.Length; index++)
                    canvas.DrawRect(0, index * height, width, height, new SKPaint { Color = colors[index] });
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            File.WriteAllBytes(path, data.ToArray());
        }

        string Folder(string name, string type, int width, int height)
        {
            var directory = Directory.CreateDirectory(Path.Combine(root, "Textures", name)).FullName;
            File.WriteAllText(
                Path.Combine(directory, "texture.json"),
                $$"""{ "ItemName": "{{name}}", "Type": "{{type}}", "TextureWidth": {{width}}, "TextureHeight": {{height}}, "Variations": 2 }"""
            );
            return directory;
        }

        var (red, blue) = (new SKColor(255, 0, 0), new SKColor(0, 0, 255));

        var stacked = Folder("Stacked", "Character", 64, 128);
        Write(Path.Combine(stacked, "texture.png"), 64, 128, red, blue);
        Write(Path.Combine(stacked, "portrait.png"), 128, 64, red, blue);
        Write(Path.Combine(stacked, "texture_Beach.png"), 64, 128, red, blue);
        /// Not how the skins are split up
        Write(Path.Combine(stacked, "portrait_0_Winter.png"), 128, 64, red);

        var split = Folder("Split", "Character", 64, 128);
        Write(Path.Combine(split, "texture_0.png"), 64, 128, red);
        Write(Path.Combine(split, "texture_1.png"), 64, 128, blue);
        Write(Path.Combine(split, "portrait.png"), 128, 64, red);
        Write(Path.Combine(split, "portrait_Beach.png"), 128, 64, red);
        Write(Path.Combine(split, "portrait_1.png"), 128, 64, blue);

        var chest = Folder("Chest", "Craftable", 16, 32);
        Write(Path.Combine(chest, "texture.png"), 96, 32, red, blue);
        Write(Path.Combine(chest, "texture_Colored.png"), 96, 64, red, blue);

        var models = ContentPackLoaderAsync.LoadPackContents(root, ExamplePack(ctx).Manifest).Where(x => x.Season is StardewValley.Season.Spring).ToList();
        AlternativeTextureModel Model(string name, int variation) => models.Single(x => x.ForModel.String == name && x.Variation == variation);
        static string ColorOf(Microsoft.Xna.Framework.Color color) => color.R > 0 ? "red" : color.B > 0 ? "blue" : $"{color}";

        for (var variation = 0; variation < 2; variation++)
        {
            var expected = variation == 0 ? "red" : "blue";
            var model = Model("Stacked", variation);
            ctx.Equal(64, ctx.NotNull(model.PortraitRaw, $"Portrait {variation}").Height, $"Height of portrait {variation}");
            ctx.Equal(expected, ColorOf(PixelsOf(model.PortraitRaw!)(0, 0)), $"Portrait {variation}");
            ctx.Equal(expected, ColorOf(PixelsOf(ctx.NotNull(model.SpecialTextures!.Get("Beach"), $"Beach clothes {variation}"))(0, 0)), $"Beach clothes {variation}");
            ctx.Null(model.SpecialPortraits!.Get("Winter"), $"Winter portrait {variation}");

            var colored = ctx.NotNull(Model("Chest", variation).ColoredTexture, $"Layers of chest {variation}");
            ctx.Equal(64, colored.Height, $"Height of the layers of chest {variation}");
            ctx.Equal(expected, ColorOf(PixelsOf(colored)(0, 0)), $"Layers of chest {variation}");
        }
        ctx.Null(Model("Split", 0).PortraitRaw, "Portrait of a skin that has none");
        ctx.Equal("blue", ColorOf(PixelsOf(ctx.NotNull(Model("Split", 1).PortraitRaw, "Its own portrait"))(0, 0)), "Its own portrait");
        ctx.Null(Model("Split", 1).SpecialPortraits!.Get("Beach"), "Beach portrait without a number");
        yield break;
    }

    static IEnumerable<Wait> OwnLookOfTheGame(TestContext ctx)
    {
        var pack = ExamplePack(ctx);
        var root = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        ctx.Defer(() => Directory.Delete(root, recursive: true));

        /// The same two images, as two files and as one
        var chest = Path.Combine(pack.DirectoryPath, "Textures", "Craftables", "Chest");
        using var first = LoadPng(Path.Combine(chest, "texture_0.png"));
        using var second = LoadPng(Path.Combine(chest, "texture_1.png"));
        foreach (var name in new[] { "Split", "Stacked" })
        {
            var directory = Directory.CreateDirectory(Path.Combine(root, "Textures", name)).FullName;
            File.WriteAllText(
                Path.Combine(directory, "texture.json"),
                $$"""
                { "ItemName": "{{name}}", "Type": "Craftable", "TextureWidth": 16, "TextureHeight": {{first.Height}},
                  "ManualVariations": [{ "Id": -1, "Name": "Normal" }, { "Id": 0, "Name": "First" }, { "Id": 1, "Name": "Second" }] }
                """
            );
            if (name == "Split")
            {
                File.Copy(Path.Combine(chest, "texture_0.png"), Path.Combine(directory, "texture_0.png"));
                File.Copy(Path.Combine(chest, "texture_1.png"), Path.Combine(directory, "texture_1.png"));
                continue;
            }
            using var both = new SKBitmap(System.Math.Max(first.Width, second.Width), first.Height * 2);
            using (var canvas = new SKCanvas(both))
            {
                canvas.DrawBitmap(first, 0, 0);
                canvas.DrawBitmap(second, 0, first.Height);
            }
            using var image = SKImage.FromBitmap(both);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            File.WriteAllBytes(Path.Combine(directory, "texture.png"), data.ToArray());
        }

        var models = ContentPackLoaderAsync.LoadPackContents(root, pack.Manifest).Where(x => x.Season is StardewValley.Season.Spring).ToList();
        foreach (var name in new[] { "Split", "Stacked" })
        {
            var skins = models.Where(x => x.ForModel.String == name).OrderBy(x => x.Variation).ToList();
            ctx.Equal("0 First, 1 Second", string.Join(", ", skins.Select(x => $"{x.Variation} {x.DisplayName}")), $"{name}: variations");
            ctx.Null(ComparePixels(first, new SKRectI(0, 0, first.Width, first.Height), PixelsOf(skins[0].TextureRaw)), $"{name}: pixels of the first");
            ctx.Null(ComparePixels(second, new SKRectI(0, 0, second.Width, second.Height), PixelsOf(skins[1].TextureRaw)), $"{name}: pixels of the second");
        }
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
