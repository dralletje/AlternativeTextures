#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.App.Tools;
using AlternativeTextures.App.UI;
using AlternativeTextures.Framework;
using Microsoft.Xna.Framework;
using StardewValley;
using static AlternativeTextures.InGameTests.TestHelpers;
using static AlternativeTextures.InGameTests.Tests.SwatchTests;

namespace AlternativeTextures.InGameTests.Tests;

/// End to end: real mouse clicks (RealInput, through X) on the farm and in the paint bucket menu.
static class PaintBucketClickTests
{
    public static IEnumerable<InGameTest> Get() =>
        [new("Click: paint the Coop by clicking it with the paint bucket and picking a swatch from the menu", PaintCoopByClicking)];

    static IEnumerable<Wait> PaintCoopByClicking(TestContext ctx)
    {
        if (!RealInput.Available)
            throw ctx.Skip("Needs real input through X (xdotool): run it with InGameContainer/ingame.sh test");
        RequirePack(ctx);

        var farm = Game1.getFarm();
        var coop = FarmBuilding(ctx, "Coop");
        foreach (var wait in WarpTo(farm, Below(coop)))
            yield return wait;

        var paintable = IPaintable.From(coop);
        var swatch = Swatch(paintable.ModelIdentifier, 1) ?? throw new TestFailedException("Swatch pack has no Coop variation 1");

        /// The paint bucket in hand, in a free inventory slot
        var slot = Game1.player.Items.IndexOf(null);
        if (slot < 0 || slot >= Game1.player.MaxItems)
            throw ctx.Skip("No free inventory slot for the paint bucket");
        Game1.player.Items[slot] = PaintBucketTool.CreateItem();
        var originalSlot = Game1.player.CurrentToolIndex;
        Game1.player.CurrentToolIndex = slot;
        ctx.Defer(() =>
        {
            Game1.player.Items[slot] = null;
            Game1.player.CurrentToolIndex = originalSlot;
        });

        RealInput.FocusGameWindow();
        yield return Wait.Until(() => Game1.game1.IsActive, "the game window to get focus");

        /// Click a tile of the Coop's footprint
        var tile = new Vector2(coop.tileX.Value + 1, coop.tileY.Value + 1);
        foreach (var wait in RealInput.Click(RealInput.ScreenOfWorld((tile * Game1.tileSize) + new Vector2(Game1.tileSize / 2)), hoverTicks: 30))
            yield return wait;
        yield return Wait.Until(() => Game1.activeClickableMenu is GridMenu, "the paint bucket menu to open");
        var menu = (GridMenu)Game1.activeClickableMenu;

        var items = menu.Items.OfType<TextureGridMenuItem>().ToList();
        ctx.True(items.Any(item => item.TextureIdentifier.Owner == AlternativeTextures.DEFAULT_OWNER), "Menu offers the vanilla look");
        var target =
            items.FirstOrDefault(item => item.TextureIdentifier == swatch.UniqueIdentifierWithoutSeason)
            ?? throw new TestFailedException($"Menu doesn't offer swatch 1 (has {string.Join(", ", items.Select(i => i.TextureIdentifier))})");

        /// Let the menu be seen (and its previews drawn) for a moment
        yield return Wait.Draws(60);
        var frame = menu.FrameOf(target);
        if (frame is null)
        {
            menu.ScrollTo(items.IndexOf(target));
            yield return Wait.Draws(5);
            frame = menu.FrameOf(target) ?? throw new TestFailedException("Swatch 1 isn't drawn, even after scrolling to it");
        }

        foreach (var wait in RealInput.Click(RealInput.ScreenOfUi(frame.Value.Center), hoverTicks: 40))
            yield return wait;
        yield return Wait.Until(() => Game1.activeClickableMenu is null, "the menu to close after picking");

        ctx.Equal(swatch.UniqueIdentifierWithoutSeason, paintable.TextureIdentifier, "Coop texture after clicking swatch 1");
        yield return Wait.Draws(60);
    }
}
#endif
