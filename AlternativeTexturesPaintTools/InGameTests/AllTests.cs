#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.InGameTests;
using StardewModdingAPI;

namespace AlternativeTexturesPaintTools.InGameTests;

static class AllTests
{
    /// The random mod gives what these tests make a skin
    public static IEnumerable<InGameTest> Get(IModRegistry mods) =>
        mods.IsLoaded("dralletje.AlternativeTexturesRandom")
            ? []
            : new[]
            {
                new PatchTests(mods.ModID, ["Game1.drawMouseCursor", "Tool.beginUsing", "GameLocation.checkAction"]).Get(),
                PreviewTests.Get(),
                LookTests.Get(),
                PaintBucketClickTests.Get(),
                ControllerTests.Get(),
                GridMenuTests.Get(),
            }.SelectMany(tests => tests);
}
#endif
