#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using StardewModdingAPI;
using AlternativeTextures.InGameTests.Tests;

namespace AlternativeTextures.InGameTests;

static class AllTests
{
    /// Order matters a bit: farm tests first, the farmhouse (decorations) last, so we warp as little as possible.
    public static IEnumerable<InGameTest> Get(IModRegistry mods) =>
        mods.IsLoaded(RandomTests.ModId) ? RandomTests.Get() : WithoutOtherMods();

    static IEnumerable<InGameTest> WithoutOtherMods() =>
        new[]
        {
            ContentPackTests.Get(),
            PatchTests.Get(),
            ParsingTests.Get(),
            WorldTests.Get(),
            CreatureTests.Get(),
            ApiTests.Get(),
            PreviewTests.Get(),
            SwatchTests.Get(),
            PaintBucketClickTests.Get(),
            ControllerTests.Get(),
            RenderTests.Get(),
            GridMenuTests.Get(),
            DecorationTests.Get(),
        }.SelectMany(tests => tests);
}
#endif
