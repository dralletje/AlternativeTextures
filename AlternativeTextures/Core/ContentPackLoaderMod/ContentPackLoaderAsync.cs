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
        var textureFolders = new DirectoryInfo(texturesRootFolder).GetDirectories("*", SearchOption.AllDirectories);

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
                            /// Backwards compatibility
                            { Type: TextureType.Building }
                                when name.Equals("Log Cabin", StringComparison.OrdinalIgnoreCase) => "Cabin",
                            { Type: TextureType.Building }
                                when name.Equals("Plank Cabin", StringComparison.OrdinalIgnoreCase) => "Cabin",
                            { Type: TextureType.Building }
                                when name.Equals("Stone Cabin", StringComparison.OrdinalIgnoreCase) => "Cabin",

                            /// Something with forcing the item name to "Grass" for translations?
                            /// Don't really know
                            { Type: TextureType.Grass } => "Grass",

                            _ => name,
                        }
                    )
                    .ToList();

                var type = file.Type switch
                {
                    /// Backwards compatible renaming
                    TextureType.Craftable
                        when names.Any(n => n.Equals("Artifact Spot", StringComparison.OrdinalIgnoreCase)) =>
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

                var variations =
                    file.ManualVariations.Count == 0
                        ? Enumerable.Range(0, file.Variations).Select(index => new VariationFromFile() { Id = index })
                        : file.ManualVariations;

                /// Materialized once, so every model/season shares the same decoded `ImageBytes`
                /// instead of re-reading and re-decoding the PNG for each of them.
                var textureVariations = (
                    File.Exists(Path.Combine(textureFolder.FullName, "texture.png"))
                        ? LoadTexturesFromSingleFile(file, textureFolder.FullName)
                        : LoadTexturesFromMultipleFiles(file, textureFolder.FullName)
                ).ToList();

                /// Not checking now if there are more `textureVariations` than there are `variations`,
                /// but that might something we might want to add
                var variationCombination = Enumerable.Zip(variations, textureVariations).ToList();

                /// When no seasons are defined, the texture applies to all seasons
                var seasons =
                    file.Seasons.Count == 0 ? [Season.Spring, Season.Summer, Season.Fall, Season.Winter] : file.Seasons;

                foreach (var modelIdentifier in models)
                {
                    foreach (var season in seasons)
                    {
                        var mutable_TextureModels = new List<AlternativeTextureModel>();
                        foreach (var (variation, texture) in variationCombination)
                        {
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
                                    TextureHeight = file.TextureHeight,
                                    TextureWidth = file.TextureWidth,

                                    DisplayName = variation.Name,
                                    Keywords = [.. file.Keywords, .. variation.Keywords, contentPackManifest.UniqueID],

                                    IgnoreBuildingColorMask = file.IgnoreBuildingColorMask,
                                    /// TODO: `file.Animation` is not loaded yet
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

        /// We should really only have one file per model+season pair,
        /// but implicit seasons do take a backseat to explicit ones
        foreach (var group in mutable_files.GroupBy(x => x.Id))
        {
            /// So we allow groups with 2 files, one implicit one explicit.
            /// That is the only case where we allow a group bigger than one.
            switch (group.ToList())
            {
                case []:
                    /// Huh
                    break;

                case [var file]:
                    foreach (var texture in file.Models)
                    {
                        yield return texture;
                    }
                    break;

                case [var file1, var file2]:
                    var fileToUse = (file1, file2) switch
                    {
                        ({ IsImplicitSeason: false } explicitFile, { IsImplicitSeason: false }) => explicitFile,
                        ({ IsImplicitSeason: true }, { IsImplicitSeason: false } explicitFile) => explicitFile,
                        _ => null,
                    };
                    if (fileToUse is not null)
                    {
                        foreach (var texture in fileToUse.Models)
                        {
                            yield return texture;
                        }
                    }
                    else
                    {
                        Monitor.Log(
                            $"{TAG} provided colliding textures for {group.Key.ToString().Green()}.".BrightBlack(),
                            LogLevel.Warn
                        );
                    }

                    break;
                default:
                    /// OOofff
                    Monitor.Log(
                        $"{TAG} provided colliding textures for {group.Key.ToString().Green()}.".BrightBlack(),
                        LogLevel.Warn
                    );
                    break;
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

    internal static IEnumerable<ImageBytes> LoadTexturesFromMultipleFiles(
        AlternativeTextureFile textureFile,
        string textureFolder
    )
    {
        var textureFileNames = Directory
            .GetFiles(textureFolder, "texture_*.png")
            .Select(t => Path.GetFileName(t))
            .Where(t => t.Any(char.IsDigit))
            .OrderBy(t => Int32.Parse(Regex.Match(t, @"\d+").Value));

        if (textureFileNames.Count() == 0)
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
