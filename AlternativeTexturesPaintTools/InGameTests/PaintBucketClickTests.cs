#if INGAME_TESTS
using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTexturesPaintTools.Tools;
using AlternativeTexturesPaintTools.UI;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Characters;
using AlternativeTextures.InGameTests;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTexturesPaintTools.InGameTests;

/// End to end: real mouse clicks (RealInput, through X) on the farm and in the paint bucket menu.
static class PaintBucketClickTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("Click: paint the Coop by clicking it with the paint bucket and picking a swatch from the menu", PaintCoopByClicking),
            new("Click: give a horse a skin by clicking it with the scissors and picking one from the menu", CutHorseByClicking),
        ];

    static IEnumerable<Wait> PaintCoopByClicking(TestContext ctx)
    {
        if (!RealInput.Available)
            throw ctx.Skip("Needs real input through X (xdotool): run it with InGameContainer/ingame.sh test");
        RequirePack(ctx);

        var farm = Game1.getFarm();
        var coop = FarmBuilding(ctx, "Coop");
        foreach (var wait in WarpTo(farm, Below(coop)))
            yield return wait;

        var thing = new WorldObject.Building(coop);
        var swatch =
            thing.LookOptions.FirstOrDefault(option => option.Skin?.PackId == SwatchPackId && option.Look.SkinId.EndsWith("_1"))?.Look
            ?? throw new TestFailedException("Swatch pack has no Coop variation 1");

        /// A tile of the Coop's footprint
        var tile = new Vector2(coop.tileX.Value + 1, coop.tileY.Value + 1);
        foreach (var wait in PickByClicking(ctx, PaintBucketTool.CreateItem(), thing, (tile * Game1.tileSize) + new Vector2(Game1.tileSize / 2), swatch, Look.OfGame()))
            yield return wait;
    }

    static IEnumerable<Wait> CutHorseByClicking(TestContext ctx)
    {
        if (!RealInput.Available)
            throw ctx.Skip("Needs real input through X (xdotool): run it with InGameContainer/ingame.sh test");
        foreach (var wait in WarpToFarm())
            yield return wait;

        var horse = PlaceCreature(ctx, new Horse(Guid.NewGuid(), 0, 0));
        var thing = new WorldObject.Creature(horse);
        var skin = thing.LookOptions.First(option => option.Skin?.PackId == ExamplePackId).Look;
        foreach (var wait in PickByClicking(ctx, ScissorsTool.CreateItem(), thing, horse.GetBoundingBox().Center.ToVector2(), skin, Look.OfGame()))
            yield return wait;
        ctx.Null(Game1.player.mount, "The horse the player is on");
        ctx.True(horse.Sprite.Texture.Name.Contains(ExamplePackId), $"The horse is drawn with it, got {horse.Sprite.Texture.Name}");
    }

    /// Click something with a tool in hand, and then a look in the menu
    static IEnumerable<Wait> PickByClicking(TestContext ctx, Item tool, WorldObject thing, Vector2 position, Look swatch, Look normal)
    {
        /// The tool in hand, in a free inventory slot
        var slot = Game1.player.Items.IndexOf(null);
        if (slot < 0 || slot >= Game1.player.MaxItems)
            throw ctx.Skip("No free inventory slot for the tool");
        Game1.player.Items[slot] = tool;
        var originalSlot = Game1.player.CurrentToolIndex;
        Game1.player.CurrentToolIndex = slot;
        ctx.Defer(() =>
        {
            Game1.player.Items[slot] = null;
            Game1.player.CurrentToolIndex = originalSlot;
        });

        RealInput.FocusGameWindow();
        yield return Wait.Until(() => Game1.game1.IsActive, "the game window to get focus");

        foreach (var wait in RealInput.Click(RealInput.ScreenOfWorld(position), hoverTicks: 30))
            yield return wait;
        yield return Wait.Until(() => Game1.activeClickableMenu is GridMenu, "the menu to open");
        var menu = (GridMenu)Game1.activeClickableMenu;

        var items = menu.Items.OfType<LookMenuItem>().ToList();
        ctx.True(items.Any(item => item.Option.Look == normal), "Menu offers the vanilla look");
        var target =
            items.FirstOrDefault(item => item.Option.Look == swatch)
            ?? throw new TestFailedException($"Menu doesn't offer {swatch} (has {string.Join(", ", items.Select(i => i.Option.Look))})");

        /// Let the menu be seen (and its previews drawn) for a moment
        yield return Wait.Draws(60);
        var frame = menu.FrameOf(target);
        if (frame is null)
        {
            menu.ScrollTo(items.IndexOf(target));
            yield return Wait.Draws(5);
            frame = menu.FrameOf(target) ?? throw new TestFailedException($"{swatch} isn't drawn, even after scrolling to it");
        }

        foreach (var wait in RealInput.Click(RealInput.ScreenOfUi(frame.Value.Center), hoverTicks: 40))
            yield return wait;
        yield return Wait.Until(() => Game1.activeClickableMenu is null, "the menu to close after picking");

        ctx.Equal(swatch, thing.CurrentLook, $"Look of {thing} after clicking one in the menu");
        yield return Wait.Draws(60);
    }
}
#endif
