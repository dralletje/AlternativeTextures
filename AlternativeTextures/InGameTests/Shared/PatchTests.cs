#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

namespace AlternativeTextures.InGameTests;

/// Of one mod, `owner`
sealed class PatchTests(string owner, string[] expected)
{

    public IEnumerable<InGameTest> Get() =>
        [
            new($"Patches: every Harmony patch is applied exactly once ({owner})", NoDuplicatePatches),
            new($"Patches: key patches are in place ({owner})", KeyPatchesApplied),
        ];

    List<(System.Reflection.MethodBase Original, Patch Patch)> OurPatches() =>
        [
            .. Harmony
                .GetAllPatchedMethods()
                .SelectMany(original =>
                {
                    var info = Harmony.GetPatchInfo(original);
                    return info.Prefixes.Concat(info.Postfixes).Concat(info.Transpilers).Concat(info.Finalizers)
                        .Where(patch => patch.owner == owner)
                        .Select(patch => (original, patch));
                }),
        ];

    IEnumerable<Wait> NoDuplicatePatches(TestContext ctx)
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

    IEnumerable<Wait> KeyPatchesApplied(TestContext ctx)
    {
        var patched = OurPatches().Select(p => $"{p.Original.DeclaringType?.Name}.{p.Original.Name}").ToHashSet();
        var missing = expected.Where(name => !patched.Contains(name)).ToList();
        ctx.True(missing.Count == 0, $"Not patched: {string.Join(", ", missing)}");
        yield break;
    }
}
#endif
