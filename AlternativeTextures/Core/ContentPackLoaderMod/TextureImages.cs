using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using AlternativeTextures.Framework;
using SkiaSharp;
using StardewModdingAPI;

namespace AlternativeTextures.ContentPackLoaderMod;

/// Reads the images in a folder of a content pack, cut up into one for each variation
static class TextureImages
{
    const int MaxHeight = 16384;

    public static List<ImageBytes> Load(AlternativeTextureFile file, string folder) =>
        [.. File.Exists(Path.Combine(folder, "texture.png")) ? FromOneFile(file, folder) : FromSplitFiles(file, folder)];

    static IEnumerable<ImageBytes> FromOneFile(AlternativeTextureFile file, string folder)
    {
        using var bitmap = DecodeOrThrow(Path.Combine(folder, "texture.png"));

        if (bitmap.Height >= MaxHeight)
            throw new ContentPackTextureException($"The texture has a height larger than {MaxHeight} pixels");

        if (file.Type is TextureType.Decoration)
        {
            if (bitmap.Width != 256)
                throw new ContentPackTextureException("The required image width is 256 for Decoration types (wallpapers / floors)");

            var (width, height) = file.ItemName switch
            {
                "Floor" => (32, 32),
                "Wallpaper" => (16, 48),
                _ => throw new ContentPackTextureException("Type = Decoration, but itemName is not Floor or Wallpaper"),
            };
            /// The game only uses the first one of each sheet, and counts on sheets being this wide
            for (var top = 0; top + height <= bitmap.Height; top += height)
                for (var left = 0; left < bitmap.Width; left += width)
                    yield return Cut(bitmap, SKRectI.Create(left, top, width, height), sheetWidth: 256);
            yield break;
        }

        if (file.TextureHeight <= 0)
            throw new ContentPackTextureException($"TextureHeight has to be more than 0, and it's {file.TextureHeight}");
        if (bitmap.Height % file.TextureHeight != 0)
            throw new ContentPackTextureException(
                $"Texture file height is not a multiple of provided TextureHeight (defined: {file.TextureHeight}, actual: {bitmap.Height})"
            );

        for (var top = 0; top < bitmap.Height; top += file.TextureHeight)
            yield return Cut(bitmap, SKRectI.Create(0, top, bitmap.Width, file.TextureHeight));
    }

    static IEnumerable<ImageBytes> FromSplitFiles(AlternativeTextureFile file, string folder)
    {
        var images = SplitTextures(folder);
        if (images.Count == 0)
            throw new ContentPackTextureException("No associated texture.png or split textures (texture_1.png, texture_2.png, etc.)");

        if (file.Type is TextureType.Decoration)
            throw new ContentPackTextureException(
                "Split textures (texture_1.png, texture_2.png, etc.) are not allowed for Decoration types (wallpapers / floors)"
            );

        foreach (var (path, _) in images)
        {
            using var bitmap = DecodeOrThrow(path);
            yield return Cut(bitmap, SKRectI.Create(bitmap.Width, bitmap.Height));
        }
    }

    /// Without the ones like texture_1_Beach.png, see LoadExtra
    static List<(string Path, int Number)> SplitTextures(string folder) =>
        [
            .. Directory
                .GetFiles(folder, "texture_*.png")
                .Where(path => !Regex.IsMatch(Path.GetFileName(path), @"^texture_\d+_[A-Za-z]"))
                .Select(path => (path, number: Regex.Match(Path.GetFileName(path), @"\d+")))
                .Where(x => x.number.Success)
                .Select(x => (x.path, int.Parse(x.number.Value)))
                .OrderBy(x => x.Item2),
        ];

    static SKBitmap? Decode(string path)
    {
        using var stream = File.OpenRead(path);
        return SKBitmap.Decode(stream);
    }

    static SKBitmap DecodeOrThrow(string path) => Decode(path) ?? throw new ContentPackTextureException("This doesn't seem to be a valid PNG image.");

    /// Also gives it the layout that MonoGame needs, which is another one than that of a decoded image
    static ImageBytes Cut(SKBitmap source, SKRectI area, int? sheetWidth = null)
    {
        using var target = new SKBitmap(new SKImageInfo(sheetWidth ?? area.Width, area.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(target);
        canvas.Clear(SKColors.Transparent);
        canvas.DrawBitmap(source, area, SKRect.Create(area.Width, area.Height));
        return new() { Bytes = target.Bytes, Width = target.Width, Height = target.Height };
    }

    ///////////////////////////////////////////////////////////////

    /// The size of one expression in a portrait sheet
    const int PortraitSize = 64;

    /// The other images of one variation: its portrait, and those by what's at the end of their name
    public sealed record ExtraImages(ImageBytes? Portrait, SpecialSheets Textures, SpecialSheets Portraits);

    static readonly Regex ExtraImageName = new(@"^(?<kind>texture|portrait)(_(?<number>\d+))?(_(?<suffix>[A-Za-z]\w*))?\.png$");

    /// What villagers (portrait, texture_Beach, portrait_Beach) and chests (texture_Colored) can have next to their skin.
    /// Split up like the skins: portrait.png next to texture.png, and portrait_1.png next to texture_1.png.
    public static List<ExtraImages>? LoadExtra(AlternativeTextureFile file, string textureFolder, string relativeFolderName, int count)
    {
        var isVillager = file.Type is TextureType.Character;
        if (!isVillager && file.Type is not TextureType.Craftable)
            return null;

        var isOneFile = File.Exists(Path.Combine(textureFolder, "texture.png"));
        var numbers = isOneFile
            ? Enumerable.Range(0, count).ToList()
            : SplitTextures(textureFolder).Select(x => x.Number).ToList();

        var images = new Dictionary<(int number, bool isPortrait), Dictionary<string, ImageBytes>>();
        foreach (var path in Directory.GetFiles(textureFolder, "*.png"))
        {
            var match = ExtraImageName.Match(Path.GetFileName(path));
            var isPortrait = match.Groups["kind"].Value == "portrait";
            var suffix = match.Groups["suffix"].Value;
            /// texture.png and texture_1.png are the skins themselves
            if (!match.Success || (!isPortrait && suffix == ""))
                continue;
            if (!isVillager && (isPortrait || !suffix.Equals(AlternativeTextureModel.ColoredSuffix, StringComparison.OrdinalIgnoreCase)))
                continue;

            var number = match.Groups["number"].Success ? int.Parse(match.Groups["number"].Value) : (int?)null;
            /// The skin is still fine without it
            if (ProblemWhenLoading(path, isPortrait, number, suffix) is { } problem)
                Monitor.Log($"{relativeFolderName}/{Path.GetFileName(path)} isn't used: {problem}", LogLevel.Warn);

            string? ProblemWhenLoading(string path, bool isPortrait, int? number, string suffix)
            {
                if (isOneFile && number is not null)
                    return "the skins are in one texture.png, so this has to be one file without a number too";
                if (!isOneFile && number is null)
                    return "every skin has its own file, so this needs the number of one";
                if (number is { } only && !numbers.Contains(only))
                    return $"there's no texture_{only}.png";

                using var bitmap = Decode(path);
                if (bitmap is null)
                    return "it doesn't seem to be a valid PNG image";

                List<int> variations = number is { } one ? [one] : numbers;
                var height = bitmap.Height / variations.Count;
                if (bitmap.Height % variations.Count != 0)
                    return $"it's {bitmap.Height} pixels high, which can't be split into {variations.Count} variations";
                var size = $"{bitmap.Width}x{height}{(variations.Count > 1 ? " for each variation" : "")}";
                if (isPortrait && (bitmap.Width % PortraitSize != 0 || height % PortraitSize != 0))
                    return $"it's {size}, which doesn't fit expressions of {PortraitSize}x{PortraitSize}";
                if (!isVillager && (bitmap.Width % file.TextureWidth != 0 || height != file.TextureHeight * 2))
                    return $"it's {size}, but it needs two rows of sprites of {file.TextureWidth}x{file.TextureHeight}";

                foreach (var (variation, index) in variations.Select((variation, index) => (variation, index)))
                {
                    if (!images.TryGetValue((variation, isPortrait), out var bySuffix))
                        images[(variation, isPortrait)] = bySuffix = [with(StringComparer.OrdinalIgnoreCase)];
                    bySuffix[suffix] = Cut(bitmap, SKRectI.Create(0, index * height, bitmap.Width, height));
                }
                return null;
            }
        }

        return numbers
            .Select(number =>
            {
                var portraits = images.GetValueOrDefault((number, true)) ?? [];
                return new ExtraImages(
                    portraits.GetValueOrDefault(""),
                    new SpecialSheets($"{relativeFolderName}/texture_{number}", images.GetValueOrDefault((number, false)) ?? []),
                    new SpecialSheets($"{relativeFolderName}/portrait_{number}", portraits)
                );
            })
            .ToList();
    }
}
