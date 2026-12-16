#if INGAME_TESTS
global using Dral.Stardew.InGameTests;
global using static AlternativeTextures.InGameTests.ExamplePacks;
global using static Dral.Stardew.InGameTests.WorldHelpers;

namespace AlternativeTextures.InGameTests;

/// The content packs in `Mods/Examples`, which are always there in the in-game tests
static class ExamplePacks
{
    public const string ExamplePackId = "ExampleAuthor.ExampleAlternativeTexturesPack";

    /// See SwatchTests
    public const string SwatchPackId = "dralletje.AT.TestSwatches";

    /// Raincoats for Abigail
    public const string VillagerPackId = "dralletje.AT.ExampleVillager";

    /// Exceptions in these fail a test
    public static readonly string[] OurNamespaces = ["AlternativeTextures", "AlternativeTexturesPaintTools", "Dral", "DralGeometry"];

    public static void RequirePack(TestContext ctx)
    {
        if (!ctx.Helper.ModRegistry.IsLoaded(SwatchPackId))
            throw ctx.Skip($"Content pack {SwatchPackId} isn't installed");
    }
}
#endif
