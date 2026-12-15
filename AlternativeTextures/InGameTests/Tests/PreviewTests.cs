#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.Framework;
using AlternativeTextures.Framework.Paintable;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.TerrainFeatures;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTextures.InGameTests.Tests;

/// The pictures in the paint bucket menu. What they look like with the game's own textures is compared with the game in
/// Packages/Dral.Stardew.Tests; this is about packs' textures, with the mod's patches running.
static class PreviewTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("Preview: floor shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new Flooring("0"))),
            new("Preview: tree shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new Tree("1", 5))),
            new("Preview: tea bush shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateBush(Bush.greenTeaBush))),
            new("Preview: medium bush shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateBush(Bush.mediumBush))),
            new("Preview: fruit tree shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new FruitTree("633", 4), Season.Summer)),
            new("Preview: grass shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, new Grass(Grass.springGrass, 4))),
            new("Preview: crop shows the chosen texture, and the normal one for Default, also once painted", ctx => Preview(ctx, CreateCrop())),
        ];

    static Bush CreateBush(int size)
    {
        var bush = new Bush();
        bush.size.Value = size;
        return bush;
    }

    /// Poppy
    static HoeDirt CreateCrop() => new(0, Game1.getFarm()) { crop = new Crop("453", 1, 1, Game1.getFarm()) };

    static IEnumerable<Wait> Preview(TestContext ctx, TerrainFeature feature, Season? season = null)
    {
        /// For what the example pack only has in one season
        if (season is { } inSeason)
            SetOption(ctx, () => Game1.season, value => Game1.season = value, inSeason);

        foreach (var wait in WarpToFarm())
            yield return wait;

        var location = Game1.currentLocation;
        var tile = FindFreeTile(ctx, location, Game1.player.Tile);
        location.terrainFeatures.Add(tile, feature);
        ctx.Defer(() => location.terrainFeatures.Remove(tile));

        var worldObject = new WorldObject.TerrainFeature(feature);
        var paintable = ctx.NotNull(IPaintable.From(worldObject), "Paintable");
        var skin = ExampleTexture(paintable.ModelIdentifier, 0) ?? throw ctx.Skip($"Example pack has no {paintable.ModelIdentifier} in {Game1.season}");

        void Check(string when)
        {
            ctx.True(TexturesIn(skin.UniqueIdentifierWithoutSeason, worldObject).Contains(skin.Texture), $"Preview of the pack's texture uses it, {when}");

            var normal = TexturesIn(TextureIdentifierWithoutSeason.DefaultFor(paintable.ModelIdentifier), worldObject);
            ctx.True(normal.Count > 0, $"Default has a preview, {when}");
            ctx.False(normal.Contains(skin.Texture), $"Default doesn't show the pack's texture, {when}");
            ctx.True(normal.All(texture => !texture.Name.Contains(ExamplePackId)), $"Default only uses the game's textures, {when}");
        }

        Check("before painting");
        paintable.ApplyTexture(skin.UniqueIdentifierWithoutSeason);
        yield return Wait.Draws(5);
        Check("after painting");
    }

    static List<Texture2D> TexturesIn(TextureIdentifierWithoutSeason texture, WorldObject worldObject) =>
        DrawPaintable.PreviewTexture(texture.WithSeason(Game1.season), worldObject) is Sprite sprite
            ? [.. sprite.Parts.Select(part => part.Drawable).OfType<TextureSprite>().Select(part => part.Texture)]
            : [];
}
#endif
