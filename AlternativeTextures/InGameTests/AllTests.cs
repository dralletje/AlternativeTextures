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
        TwoPlayers.Enabled ? MultiplayerTests.Get()
        : mods.IsLoaded(RandomTests.ModId) ? RandomTests.Get()
        : mods.IsLoaded(OutfitTests.ModId) ? OutfitTests.Get()
        : mods.IsLoaded(TractorTests.ModId) ? [.. TractorTests.Get(), .. WithoutOtherMods()]
        : WithoutOtherMods();

    static IEnumerable<InGameTest> WithoutOtherMods() =>
        new[]
        {
            ContentPackTests.Get(),
            new PatchTests(AlternativeTextures.MOD_ID, ["Furniture.draw", "Tree.ChooseTexture"]).Get(),
            ParsingTests.Get(),
            WorldTests.Get(),
            CreatureTests.Get(),
            ApiTests.Get(),
            SwatchTests.Get(),
            DrawTests.Get(),
            AnimationTests.Get(),
            RenderTests.Get(),
            DecorationTests.Get(),
        }.SelectMany(tests => tests);
}
#endif
