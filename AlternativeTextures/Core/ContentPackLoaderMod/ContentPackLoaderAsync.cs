using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using AlternativeTextures.Framework;
using AlternativeTextures.Framework.Managers;
using Newtonsoft.Json;
using SkiaSharp;
using StardewModdingAPI;
using StardewValley;

namespace AlternativeTextures.ContentPackLoaderMod;

static class ContentPackLoaderAsync
{
    public static void Load(IModHelper Helper, TextureManager textureManager)
    {
        var collectiveLoadingStopwatch = Stopwatch.StartNew();

        using var collection = new BlockingCollection<AlternativeTextureModel>();

        /// Load the packs in parallel
        var parallelTask = Task.Run(() =>
        {
            try
            {
                var justLoadingStopwatch = Stopwatch.StartNew();
                var result = Parallel.ForEach(
                    Helper.ContentPacks.GetOwned(),
                    (contentPack) =>
                    {
                        try
                        {
                            var textureModels = LoadPackContents(contentPack.DirectoryPath, contentPack.Manifest)
                                .ToList();

                            var shouldBeUnique = textureModels.GroupBy(model =>
                                (model.Owner, model.ForModel, model.Season)
                            );

                            foreach (var matches in shouldBeUnique)
                            {
                                var duplicateIds = matches
                                    .GroupBy(x => x.Variation)
                                    .Where(g => g.Count() > 1)
                                    .Select(g => g.Key)
                                    .ToList();

                                if (duplicateIds.Count == 0)
                                {
                                    foreach (var match in matches)
                                    {
                                        collection.Add(match);
                                    }
                                }
                                else
                                {
                                    Monitor.Log(
                                        $"Content pack {contentPack.Manifest.Name} defines duplicate variation ids "
                                            + $"[{string.Join(", ", duplicateIds)}] for {matches.Key.ForModel} "
                                            + $"(season: {matches.Key.Season}), skipping all {matches.Count()} textures for this model and season.",
                                        LogLevel.Warn
                                    );
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            Monitor.Log($"Error loading content pack {contentPack.Manifest.Name}: {ex}", LogLevel.Error);
                        }
                    }
                );

                justLoadingStopwatch.Stop();
                Monitor.Log($"Ending things: {result} in {justLoadingStopwatch.Elapsed.TotalSeconds}", LogLevel.Trace);
            }
            finally
            {
                /// Always complete, otherwise the main thread blocks forever on GetConsumingEnumerable
                collection.CompleteAdding();
            }
        });

        /// Do the last check (and the adding of the textures) in the main thread
        /// because I don't trust textureManager to be thread safe.
        foreach (var textureModel in collection.GetConsumingEnumerable())
        {
            textureManager.AddAlternativeTexture(textureModel);
        }

        try
        {
            parallelTask.Wait();
        }
        catch (Exception ex)
        {
            Monitor.Log($"Error while loading content packs: {ex}", LogLevel.Error);
        }

        collectiveLoadingStopwatch.Stop();
        Console.Log($"Finished loading all content packs in {collectiveLoadingStopwatch.Elapsed.TotalSeconds} seconds");

        // Clear the wallpaper / flooring cache
        Helper.GameContent.InvalidateCache("Data/AdditionalWallpaperFlooring");
    }

    record TextureGroup
    {
        public required (ModelIdentifier, Season) Id { get; init; }
        public required List<AlternativeTextureModel> Models { get; init; }
        public required bool IsImplicitSeason { get; init; }
        public required string TextureJsonPath { get; init; }
    }

    internal static IEnumerable<AlternativeTextureModel> LoadPackContents(
        string contentPackRootFolder,
        IManifest contentPackManifest
    )
    {
        var texturesRootFolder = Path.Combine(contentPackRootFolder, "Textures");
        /// In the order Windows gives them, also on Linux: the numbers of variations depend on it
        var textureFolders = new DirectoryInfo(texturesRootFolder)
            .GetDirectories("*", SearchOption.AllDirectories)
            .OrderBy(folder => folder.FullName.Count(character => character == Path.DirectorySeparatorChar))
            .ThenBy(folder => folder.FullName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (textureFolders.Length == 0)
            throw new ContentPackException("No folders found inside content pack");

        var mutable_files = new List<TextureGroup>();
        var TAG = $"[{contentPackManifest.Name}]".Blue();

        // Load in the alternative textures
        foreach (var textureFolder in textureFolders)
        {
            var relativeFolderName = textureFolder.FullName.Replace(contentPackRootFolder, string.Empty)[1..];
            try
            {
                if (File.Exists(Path.Combine(textureFolder.FullName, "texture.json")) is false)
                {
                    if (textureFolder.GetDirectories().Length == 0)
                        throw new ContentPackException("Texture folder is missing texture.json");

                    continue;
                }

                var modelPath = Path.Combine(textureFolder.FullName, "texture.json");
                var text = File.ReadAllText(modelPath);
                var file =
                    JsonConvert.DeserializeObject<AlternativeTextureFile>(text)
                    ?? throw new ContentPackTextureException("Couldn't parse texture.json");

                var ids = file.ItemId is null ? file.CollectiveIds : [.. file.CollectiveIds, file.ItemId];
                var names = file.ItemName is null ? file.CollectiveNames : [.. file.CollectiveNames, file.ItemName];

                if (ids.Count is 0 && names.Count is 0)
                    throw new ContentPackException("Texture has no ids or names");

                if (
                    file.ManualVariations.Any(v => v.Id == 0) is false
                    && file.ManualVariations.Any(v => v.Id == 1) is true
                )
                    throw new ContentPackTextureException("ManualVariations contains an Id = 1, but not an Id = 0");

                /// Name changes for backward compatibility
                names = names
                    .Select(name =>
                        file switch
                        {
                            /// Something with forcing the item name to "Grass" for translations?
                            /// Don't really know
                            { Type: TextureType.Grass } => "Grass",

                            _ => OldNames.Update(file.Type, name),
                        }
                    )
                    .ToList();

                var type = file.Type switch
                {
                    /// Backwards compatible renaming
                    TextureType.Craftable
                        when names.Any(n => n.Equals("Artifact Spot", StringComparison.OrdinalIgnoreCase))
                            || ids.Any(id => id is "590" or "(O)590") =>
                        TextureType.ArtifactSpot,

                    _ => file.Type,
                };

                List<ModelIdentifier> models =
                [
                    .. ids.Select(id => new ModelIdentifier
                    {
                        Type = type,
                        String = id,
                        IsName = false,
                    }),
                    .. names.Select(name => new ModelIdentifier
                    {
                        Type = type,
                        String = name,
                        IsName = true,
                    }),
                ];

                /// Variation -1 is the game's own look, so it has no image in the pack. We don't do anything with it.
                /// TODO Think about what we want with -1 (the original mod had things like its ChanceWeight), and with extra
                /// properties on variations in general. Those can be different for each season: every season can have its
                /// own texture.json for the same thing, so the same variation can say something else in each of them.
                var manualVariations = file.ManualVariations.Where(variation => variation.Id >= 0).ToList();
                var variations =
                    manualVariations.Count == 0
                        ? Enumerable.Range(0, file.Variations).Select(index => new VariationFromFile() { Id = index })
                        : manualVariations;

                /// Materialized once, so every model/season shares the same decoded `ImageBytes`
                /// instead of re-reading and re-decoding the PNG for each of them.
                var textureVariations = (
                    File.Exists(Path.Combine(textureFolder.FullName, "texture.png"))
                        ? LoadTexturesFromSingleFile(file, textureFolder.FullName)
                        : LoadTexturesFromMultipleFiles(file, textureFolder.FullName)
                ).ToList();

                /// Not checking now if there are more `textureVariations` than there are `variations`,
                /// but that might something we might want to add
                var variationCombination = Enumerable.Zip(variations, textureVariations, Enumerable.Range(0, textureVariations.Count)).ToList();

                var extraImages = LoadExtraImages(file, textureFolder.FullName, relativeFolderName, textureVariations.Count);

                /// When no seasons are defined, the texture applies to all seasons
                var seasons =
                    file.Seasons.Count == 0 ? [Season.Spring, Season.Summer, Season.Fall, Season.Winter] : file.Seasons;

                /// Different names can be for the same thing, like the old names of cabins
                foreach (var modelIdentifier in models.Distinct())
                {
                    foreach (var season in seasons.Distinct())
                    {
                        var mutable_TextureModels = new List<AlternativeTextureModel>();
                        foreach (var (variation, texture, index) in variationCombination)
                        {
                            var animation =
                                variation.Animation.Count > 0 ? new SkinAnimation(variation.Animation, file.AnimateInSync)
                                : file.Animation.Count > 0 ? new SkinAnimation(file.Animation, file.AnimateInSync)
                                : null;

                            if (texture.Height <= 0)
                                throw new ContentPackException($"[{relativeFolderName}] Texture height <= 0 {texture}");
                            if (texture.Width <= 0)
                                throw new ContentPackException($"[{relativeFolderName}] Texture width <= 0 {texture}");

                            mutable_TextureModels.Add(
                                new AlternativeTextureModel()
                                {
                                    PackManifest = contentPackManifest,
                                    ForModel = modelIdentifier,
                                    Variation = variation.Id,
                                    Season = season,

                                    TextureRaw = new()
                                    {
                                        Bytes = texture.Bytes,
                                        Width = texture.Width,
                                        Height = texture.Height,
                                    },
                                    PortraitRaw = extraImages?[index].Portrait,
                                    SpecialTextures = extraImages?[index].Textures,
                                    SpecialPortraits = extraImages?[index].Portraits,
                                    TextureHeight = file.TextureHeight,
                                    TextureWidth = file.TextureWidth,

                                    DisplayName = variation.Name,
                                    Keywords = [.. file.Keywords, .. variation.Keywords, contentPackManifest.UniqueID],

                                    IgnoreBuildingColorMask = file.IgnoreBuildingColorMask,
                                    Animation = animation,
                                }
                            );
                        }
                        mutable_files.Add(
                            new()
                            {
                                Id = (modelIdentifier, season),
                                Models = mutable_TextureModels,
                                IsImplicitSeason = file.Seasons.Count == 0,
                                TextureJsonPath = relativeFolderName,
                            }
                        );
                    }
                }
            }
            catch (JsonException error)
            {
                Monitor.Log(
                    PrettyPrint.InspectFormat(
                        $"{TAG:raw} Error loading {$"{relativeFolderName}/texture.json"}: {error.Message.Red():raw}"
                    ),
                    LogLevel.Warn
                );
            }
            catch (Exception error)
            {
                Monitor.Log($"{TAG} Error loading texture {relativeFolderName}: {error}".BrightBlack(), LogLevel.Warn);
            }
        }

        foreach (var group in mutable_files.GroupBy(x => x.Id))
        {
            /// Files that name this season go before those for all seasons
            var files = group.Where(x => !x.IsImplicitSeason).ToList();
            if (files.Count == 0)
                files = [.. group];

            /// Several files for the same thing are one long list of variations. The game saves their numbers, so the last
            /// file keeps its own: the original mod only used that one.
            var firstFree = 0;
            foreach (var file in files.AsEnumerable().Reverse())
            {
                var offset = firstFree;
                foreach (var texture in file.Models)
                {
                    var variation = texture.Variation + offset;
                    firstFree = Math.Max(firstFree, variation + 1);
                    yield return texture with { Variation = variation };
                }
            }
        }
    }

    internal static IEnumerable<ImageBytes> LoadTexturesFromSingleFile(
        AlternativeTextureFile textureFile,
        string textureFolderPath
    )
    {
        var filePath = Path.Combine(textureFolderPath, "texture.png");

        using var stream = File.OpenRead(filePath);
        using var bitmap =
            SKBitmap.Decode(stream)
            ?? throw new ContentPackTextureException($"This doesn't seem to be a valid PNG image.");

        if (bitmap.Height >= AlternativeTextureModel.MAX_TEXTURE_HEIGHT)
            throw new ContentPackTextureException("The texture has a height larger than 16384 pixels");

        if (textureFile.Type == TextureType.Decoration)
        {
            if (bitmap.Width != 256)
                throw new ContentPackTextureException(
                    "The required image width is 256 for Decoration types (wallpapers / floors)"
                );

            if (textureFile.ItemName == "Floor")
            {
                var texturesPerRow = 256 / 32;
                var rows = bitmap.Height / 32;
                foreach (var index in Enumerable.Range(0, rows * texturesPerRow))
                {
                    var left = (index % 8) * 32;
                    var top = (index / 8) * 32;
                    yield return LoadSubtextureSync(
                        bitmap,
                        new SKRectI(left: left, top: top, right: left + 32, bottom: top + 32),
                        /// Each floor is registered as its own `ModWallpaperOrFlooring` with `Count = 1`,
                        /// so only index 0 (the top-left 32x32 cell) is ever used. Keep the sheet 256 wide
                        /// so tile index math for index 0 matches a vanilla-shaped (16 tiles wide) sheet.
                        new(left: 0, top: 0, right: 256, bottom: 32)
                    );
                }
            }
            else if (textureFile.ItemName == "Wallpaper")
            {
                var texturesPerRow = 256 / 16;
                var rows = bitmap.Height / 48;
                foreach (var index in Enumerable.Range(0, rows * texturesPerRow))
                {
                    var left = (index % 16) * 16;
                    var top = (index / 16) * 48;
                    yield return LoadSubtextureSync(
                        bitmap,
                        new SKRectI(left: left, top: top, right: left + 16, bottom: top + 48),
                        /// Each wallpaper is registered as its own `ModWallpaperOrFlooring` with `Count = 1`,
                        /// so only index 0 (the top-left 16x48 cell) is ever used. Keep the sheet 256 wide
                        /// so tile index math for index 0 matches a vanilla-shaped (16 tiles wide) sheet.
                        new(left: 0, top: 0, right: 256, bottom: 48)
                    );
                }
            }
            else
            {
                throw new ContentPackTextureException("Type = Decoration, but itemName is not Floor or Wallpaper");
            }
        }
        else
        {
            /// We split solely based on the given TextureHeight,
            /// the image width is not checked against TextureWidth.

            if (bitmap.Height % textureFile.TextureHeight != 0)
                throw new ContentPackTextureException(
                    $"Texture file height is not a multiple of provided TextureHeight (defined: {textureFile.TextureHeight}, actual: {bitmap.Height})"
                );

            var variantionsInTexture = bitmap.Height / textureFile.TextureHeight;

            foreach (var index in Enumerable.Range(0, variantionsInTexture))
            {
                yield return LoadSubtextureSync(
                    bitmap,
                    new(
                        left: 0,
                        top: textureFile.TextureHeight * index,
                        right: bitmap.Width,
                        bottom: (textureFile.TextureHeight * index) + textureFile.TextureHeight
                    )
                );
            }
        }
    }

    public static ImageBytes LoadSubtextureSync(SKBitmap source, SKRectI sourceRect, SKRectI? destinationSize = null)
    {
        var targetInfo = new SKImageInfo(
            width: destinationSize?.Width ?? sourceRect.Width,
            height: destinationSize?.Height ?? sourceRect.Height,
            // The exact memory layout MonoGame requires (RGBA8888 + Premultiplied)
            colorType: SKColorType.Rgba8888,
            alphaType: SKAlphaType.Premul
        );

        using var targetBitmap = new SKBitmap(targetInfo);

        using var canvas = new SKCanvas(targetBitmap);
        canvas.Clear(SKColors.Transparent);

        var destRect = new SKRect(0, 0, sourceRect.Width, sourceRect.Height);
        canvas.DrawBitmap(source, sourceRect, destRect);

        // Extract the perfectly formatted byte array
        return new ImageBytes()
        {
            Bytes = targetBitmap.Bytes,
            Width = targetBitmap.Width,
            Height = targetBitmap.Height,
        };
    }

    /// The size of one expression in a portrait sheet
    const int PortraitSize = 64;

    /// The other images of one variation: its portrait, and those by what's at the end of their name
    sealed record ExtraImages(ImageBytes? Portrait, SpecialSheets Textures, SpecialSheets Portraits);

    static readonly Regex ExtraImageName = new(@"^(?<kind>texture|portrait)(_(?<number>\d+))?(_(?<suffix>[A-Za-z]\w*))?\.png$");

    /// All optional: portraits and the game's other sheets for a villager (portrait, texture_Beach and portrait_Beach), and the
    /// layers for the color of a chest (texture_Colored, see AlternativeTextureModel.ColoredTexture).
    ///
    /// They're split up in the same way as the skins. Next to texture.png, portrait.png has one for each variation, below each
    /// other. Next to texture_1.png, portrait_1.png and texture_1_Beach.png are for just that one. Nothing is shared.
    static List<ExtraImages>? LoadExtraImages(AlternativeTextureFile file, string textureFolder, string relativeFolderName, int count)
    {
        var isVillager = file.Type is TextureType.Character;
        if (!isVillager && file.Type is not TextureType.Craftable)
            return null;

        var isOneFile = File.Exists(Path.Combine(textureFolder, "texture.png"));
        var numbers = isOneFile
            ? Enumerable.Range(0, count).ToList()
            : SplitTextureNames(textureFolder).Select(name => int.Parse(Regex.Match(name, @"\d+").Value)).ToList();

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

                using var stream = File.OpenRead(path);
                using var bitmap = SKBitmap.Decode(stream);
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
                        images[(variation, isPortrait)] = bySuffix = new(StringComparer.OrdinalIgnoreCase);
                    bySuffix[suffix] = LoadSubtextureSync(bitmap, new SKRectI(0, index * height, bitmap.Width, (index + 1) * height));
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

    static List<string> SplitTextureNames(string textureFolder) =>
        [
            .. Directory
                .GetFiles(textureFolder, "texture_*.png")
                .Select(t => Path.GetFileName(t))
                .Where(t => t.Any(char.IsDigit))
                /// texture_1_Beach.png, see LoadExtraImages
                .Where(t => !Regex.IsMatch(t, @"^texture_\d+_[A-Za-z]"))
                .OrderBy(t => Int32.Parse(Regex.Match(t, @"\d+").Value)),
        ];

    internal static IEnumerable<ImageBytes> LoadTexturesFromMultipleFiles(
        AlternativeTextureFile textureFile,
        string textureFolder
    )
    {
        var textureFileNames = SplitTextureNames(textureFolder);

        if (textureFileNames.Count == 0)
            throw new ContentPackTextureException(
                "No associated texture.png or split textures (texture_1.png, texture_2.png, etc.)"
            );

        if (textureFile.Type is TextureType.Decoration)
            throw new ContentPackTextureException(
                "Split textures (texture_1.png, texture_2.png, etc.) are not allowed for Decoration types (wallpapers / floors)"
            );

        foreach (var textureFileName in textureFileNames)
        {
            using var stream = File.OpenRead(Path.Combine(textureFolder, textureFileName));
            using var bitmap =
                SKBitmap.Decode(stream)
                ?? throw new ContentPackTextureException($"This doesn't seem to be a valid PNG image.");

            /// `SKBitmap.Decode` uses the platform color type (usually BGRA8888),
            /// so convert to the RGBA8888 + Premul layout MonoGame expects.
            yield return LoadSubtextureSync(bitmap, new SKRectI(0, 0, bitmap.Width, bitmap.Height));
        }
    }
}
