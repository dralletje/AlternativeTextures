#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using AlternativeTextures.PatchDrawMod.Patches;
using HarmonyLib;
using StardewValley;

namespace AlternativeTextures.InGameTests.Tests;

static class PatchTests
{
    const string Owner = AlternativeTextures.MOD_ID;

    public static IEnumerable<InGameTest> Get() =>
        [
            new("Patches: every Harmony patch is applied exactly once", NoDuplicatePatches),
            new("Patches: key patches are in place", KeyPatchesApplied),
        ];

    static List<(System.Reflection.MethodBase Original, Patch Patch)> OurPatches() =>
        [
            .. Harmony
                .GetAllPatchedMethods()
                .SelectMany(original =>
                {
                    var info = Harmony.GetPatchInfo(original);
                    return info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers)
                        .Where(patch => patch.owner == Owner)
                        .Select(patch => (original, patch));
                }),
        ];

    static IEnumerable<Wait> NoDuplicatePatches(TestContext ctx)
    {
        var patches = OurPatches();
        ctx.Note($"{patches.Count} patches on {patches.Select(p => p.Original).Distinct().Count()} methods");

        var duplicates = patches
            .GroupBy(p => (p.Original, p.Patch.PatchMethod))
            .Where(group => group.Count() > 1)
            .Select(group => $"{group.Key.Original.DeclaringType?.Name}.{group.Key.Original.Name} ← {group.Key.PatchMethod.DeclaringType?.Name}.{group.Key.PatchMethod.Name} (x{group.Count()})")
            .ToList();

        ctx.True(duplicates.Count == 0, $"Patched more than once: {string.Join("; ", duplicates)}");
        yield break;
    }

    static IEnumerable<Wait> KeyPatchesApplied(TestContext ctx)
    {
        var patched = OurPatches().Select(p => $"{p.Original.DeclaringType?.Name}.{p.Original.Name}").ToHashSet();
        string[] expected =
        [
            "GameLocation.checkAction",
            "GameLocation.seasonUpdate",
            "Tree.ChooseTexture",
            "Game1.drawMouseCursor",
            "Tool.beginUsing",
        ];
        var missing = expected.Where(name => !patched.Contains(name)).ToList();
        ctx.True(missing.Count == 0, $"Not patched: {string.Join(", ", missing)}");
        yield break;
    }
}

static class ParsingTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("Parsing: garbage identifiers return null instead of throwing", GarbageDoesNotThrow),
            new("Parsing: every loaded texture's legacy id parses back to itself", LegacyIdsRoundTrip),
            new("Parsing: decoration ids round-trip, including names with ':'", DecorationIdsRoundTrip),
        ];

    static readonly string[] JunkNames =
    [
        "",
        ".",
        "..",
        "_",
        "a.b",
        "Owner.NotAType_Thing",
        "Owner.Craftable_",
        "Owner.Craftable",
        ".Craftable_Chest",
        "Owner.Craftable_Chest_Spring_Extra",
        "Ünïcødé.Craftable_Ch€st",
        "Some:Mod:Id",
        "Owner.Decoration.Wallpaper",
        "Owner.Decoration.Wallpaper.notanumber",
        new string('x', 10_000),
    ];

    static readonly string[] JunkVariations = ["", "x", "-1", "1.5", "99999999999999999999", " 3 "];

    static IEnumerable<Wait> GarbageDoesNotThrow(TestContext ctx)
    {
        foreach (var name in JunkNames)
        {
            var shortName = name.Length > 40 ? name[..40] + "…" : name;
            ctx.NoThrow(() => ModelIdentifier.FromString(name), $"ModelIdentifier.FromString('{shortName}')");
            ctx.NoThrow(() => DecorationIdHelper.TryFromString(name, ModelIdentifier.Wallpaper), $"DecorationIdHelper.TryFromString('{shortName}')");
            ctx.NoThrow(() => DecorationIdentifier.FromString(name), $"DecorationIdentifier.FromString('{shortName}')");

            foreach (var variation in JunkVariations)
            {
                ctx.NoThrow(() => UniqueTextureIdentifier.TryFromString(name, variation), $"UniqueTextureIdentifier.TryFromString('{shortName}', '{variation}')");
                ctx.NoThrow(() => TextureIdentifierWithoutSeason.TryFromString(name, variation), $"TextureIdentifierWithoutSeason.TryFromString('{shortName}', '{variation}')");
                ctx.NoThrow(
                    () => ctx.Null(PatchTemplate.GetTextureForUse(name, variation), "texture for junk"),
                    $"PatchTemplate.GetTextureForUse('{shortName}', '{variation}')"
                );
            }
        }
        yield break;
    }

    static IEnumerable<Wait> LegacyIdsRoundTrip(TestContext ctx)
    {
        var failures = new List<string>();
        var models = AlternativeTextures.textureManager.GetAllTextures()
            .GroupBy(model => model.UniqueIdentifierWithoutSeason)
            .Select(group => group.First())
            .ToList();

        foreach (var model in models)
        {
            var parsed = TextureIdentifierWithoutSeason.TryFromString(model.LegacyId, model.Variation.ToString());
            if (parsed != model.UniqueIdentifierWithoutSeason)
                failures.Add($"'{model.LegacyId}' #{model.Variation} → {parsed?.ToString() ?? "null"}");
        }

        ctx.Note($"{models.Count} identifiers checked");
        ctx.True(failures.Count == 0, $"{failures.Count} don't round-trip, e.g. {string.Join("; ", failures.Take(5))}");
        yield break;
    }

    static IEnumerable<Wait> DecorationIdsRoundTrip(TestContext ctx)
    {
        /// Ids the game stores in `appliedWallpaper` / `appliedFloor`
        foreach (var (text, name, variant) in new (string, string?, int)[]
        {
            ("3", null, 3),
            ("SomeMod_Walls:7", "SomeMod_Walls", 7),
            ("Some:Mod:Walls:2", "Some:Mod:Walls", 2),
        })
        {
            var parsed = ctx.NotNull(DecorationIdentifier.FromString(text), $"DecorationIdentifier.FromString('{text}')");
            ctx.Equal(new DecorationIdentifier(name, variant), parsed, $"Parsed '{text}'");
            ctx.Equal(text, parsed.ToString(), $"'{text}' back to string");
        }

        /// Our own decoration ids
        foreach (var model in AlternativeTextures.textureManager.GetAllTextures().Where(t => t.ForModel.Type is TextureType.Decoration).Take(50))
        {
            var id = model.UniqueIdentifierWithoutSeason;
            ctx.Equal(id, DecorationIdHelper.TryFromString(DecorationIdHelper.ToString(id), id.ForModel), $"Decoration id {id}");
        }
        yield break;
    }
}
#endif
