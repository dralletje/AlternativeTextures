using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using AlternativeTextures.Framework;
using AlternativeTextures.Framework.Managers;
using Newtonsoft.Json;
using StardewModdingAPI;
using StardewValley;

namespace AlternativeTextures.ContentPackLoaderMod;

static class ContentPackLoaderAsync
{
    public static void Load(IModHelper helper, TextureManager textureManager)
    {
        var clock = Stopwatch.StartNew();

        /// The packs are read at the same time, but the registry is filled by one thread, in the order of the packs
        foreach (var textures in helper.ContentPacks.GetOwned().AsParallel().AsOrdered().Select(LoadPack).ToList())
            foreach (var texture in textures)
                textureManager.AddAlternativeTexture(texture);

        Console.Log($"Finished loading all content packs in {clock.Elapsed.TotalSeconds} seconds");

        helper.GameContent.InvalidateCache("Data/AdditionalWallpaperFlooring");
    }

    static List<AlternativeTextureModel> LoadPack(IContentPack pack)
    {
        try
        {
            return
            [
                .. LoadPackContents(pack.DirectoryPath, pack.Manifest)
                    .GroupBy(texture => (texture.ForModel, texture.Season))
                    .Where(textures => HasUniqueVariations(textures, pack.Manifest))
                    .SelectMany(textures => textures),
            ];
        }
        catch (Exception error)
        {
            Monitor.Log($"Error loading content pack {pack.Manifest.Name}: {error}", LogLevel.Error);
            return [];
        }
    }

    static bool HasUniqueVariations(IGrouping<(ModelIdentifier ForModel, Season Season), AlternativeTextureModel> textures, IManifest manifest)
    {
        var duplicates = textures.GroupBy(x => x.Variation).Where(x => x.Count() > 1).Select(x => x.Key).ToList();
        if (duplicates.Count == 0)
            return true;

        Monitor.Log(
            $"Content pack {manifest.Name} defines duplicate variation ids [{string.Join(", ", duplicates)}] for {textures.Key.ForModel} "
                + $"(season: {textures.Key.Season}), skipping all {textures.Count()} textures for this model and season.",
            LogLevel.Warn
        );
        return false;
    }

    ///////////////////////////////////////////////////////////////

    /// What one texture.json has for one thing in one season
    sealed record TextureGroup(ModelIdentifier ForModel, Season Season, bool IsForAllSeasons, List<AlternativeTextureModel> Textures);

    internal static IEnumerable<AlternativeTextureModel> LoadPackContents(string packFolder, IManifest manifest)
    {
        /// In the order Windows gives them, also on Linux: the numbers of variations depend on it
        var folders = new DirectoryInfo(Path.Combine(packFolder, "Textures"))
            .GetDirectories("*", SearchOption.AllDirectories)
            .OrderBy(folder => folder.FullName.Count(character => character == Path.DirectorySeparatorChar))
            .ThenBy(folder => folder.FullName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (folders.Count == 0)
            throw new ContentPackException("No folders found inside content pack");

        var groups = new List<TextureGroup>();
        foreach (var folder in folders)
        {
            var name = Path.GetRelativePath(packFolder, folder.FullName);
            var tag = $"[{manifest.Name}]".Blue();
            try
            {
                if (File.Exists(Path.Combine(folder.FullName, "texture.json")))
                    groups.AddRange(LoadFolder(folder.FullName, name, manifest));
                else if (folder.GetDirectories().Length == 0)
                    throw new ContentPackException("Texture folder is missing texture.json");
            }
            catch (JsonException error)
            {
                Monitor.Log(PrettyPrint.InspectFormat($"{tag:raw} Error loading {$"{name}/texture.json"}: {error.Message.Red():raw}"), LogLevel.Warn);
            }
            catch (Exception error)
            {
                Monitor.Log($"{tag} Error loading texture {name}: {error}".BrightBlack(), LogLevel.Warn);
            }
        }

        return groups.GroupBy(x => (x.ForModel, x.Season)).SelectMany(Combine);
    }

    /// Several files for the same thing are one long list of variations. The game saves their numbers, so the last file keeps
    /// its own: the original mod only used that one. Files that name this season go before those for all seasons.
    static IEnumerable<AlternativeTextureModel> Combine(IEnumerable<TextureGroup> groups)
    {
        var all = groups.ToList();
        var forThisSeason = all.Where(x => !x.IsForAllSeasons).ToList();

        var firstFree = 0;
        foreach (var group in (forThisSeason.Count > 0 ? forThisSeason : all).AsEnumerable().Reverse())
        {
            var offset = firstFree;
            foreach (var texture in group.Textures)
            {
                var variation = texture.Variation + offset;
                firstFree = Math.Max(firstFree, variation + 1);
                yield return texture with { Variation = variation };
            }
        }
    }

    static List<TextureGroup> LoadFolder(string folder, string folderName, IManifest manifest)
    {
        var file =
            JsonConvert.DeserializeObject<AlternativeTextureFile>(File.ReadAllText(Path.Combine(folder, "texture.json")))
            ?? throw new ContentPackTextureException("Couldn't parse texture.json");

        if (file.ManualVariations.Any(x => x.Id == 1) && !file.ManualVariations.Any(x => x.Id == 0))
            throw new ContentPackTextureException("ManualVariations contains an Id = 1, but not an Id = 0");

        var things = ThingsIn(file);

        /// Variation -1 is the game's own look, so it has no image in the pack. Ignored for now, see TODO.md.
        var variations = file.ManualVariations.Where(x => x.Id >= 0).ToList();
        if (variations.Count == 0)
            variations = [.. Enumerable.Range(0, file.Variations).Select(index => new VariationFromFile { Id = index })];

        /// Read once, so everything that has these images shares them
        var images = TextureImages.Load(file, folder);
        var extraImages = TextureImages.LoadExtra(file, folder, folderName, images.Count);

        var isForAllSeasons = file.Seasons.Count == 0;
        var seasons = isForAllSeasons ? [.. Enum.GetValues<Season>()] : file.Seasons;

        return
        [
            .. from thing in things
            from season in seasons.Distinct()
            select new TextureGroup(
                thing,
                season,
                isForAllSeasons,
                [.. Enumerable.Zip(variations, images, Enumerable.Range(0, images.Count)).Select(x => Create(thing, season, x.First, x.Second, extraImages?[x.Third]))]
            ),
        ];

        AlternativeTextureModel Create(ModelIdentifier thing, Season season, VariationFromFile variation, ImageBytes image, TextureImages.ExtraImages? extra) =>
            new()
            {
                PackManifest = manifest,
                ForModel = thing,
                Variation = variation.Id,
                Season = season,

                TextureRaw = image,
                PortraitRaw = extra?.Portrait,
                SpecialTextures = extra?.Textures,
                SpecialPortraits = extra?.Portraits,
                TextureHeight = file.TextureHeight,
                TextureWidth = file.TextureWidth,

                DisplayName = variation.Name,
                Keywords = [.. file.Keywords, .. variation.Keywords, manifest.UniqueID],

                IgnoreBuildingColorMask = file.IgnoreBuildingColorMask,
                Animation = (variation.Animation.Count > 0 ? variation.Animation : file.Animation) is { Count: > 0 } steps
                    ? new SkinAnimation(steps, file.AnimateInSync)
                    : null,
            };
    }

    /// Each once: different names can be for the same thing, like the old names of cabins
    static List<ModelIdentifier> ThingsIn(AlternativeTextureFile file)
    {
        IEnumerable<string> ids = file.ItemId is { } id ? [.. file.CollectiveIds, id] : file.CollectiveIds;
        IEnumerable<string> names = file.ItemName is { } name ? [.. file.CollectiveNames, name] : file.CollectiveNames;

        /// Packs call grass all kinds of things
        names = names.Select(name => file.Type is TextureType.Grass ? "Grass" : OldNames.Update(file.Type, name)).ToList();

        /// These were a Craftable before they had their own type
        var isArtifactSpot =
            file.Type is TextureType.Craftable
            && (names.Contains("Artifact Spot", StringComparer.OrdinalIgnoreCase) || ids.Any(id => id is "590" or "(O)590"));
        var type = isArtifactSpot ? TextureType.ArtifactSpot : file.Type;

        List<ModelIdentifier> things =
        [
            .. ids.Select(id => new ModelIdentifier { Type = type, String = id, IsName = false }),
            .. names.Select(name => type.WithName(name)),
        ];
        return things.Count > 0 ? [.. things.Distinct()] : throw new ContentPackException("Texture has no ids or names");
    }
}
