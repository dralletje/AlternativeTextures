#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.App.Tools;
using AlternativeTextures.App.UI;
using AlternativeTextures.Framework;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Menus;
using static AlternativeTextures.InGameTests.Tests.SwatchTests;

namespace AlternativeTextures.InGameTests.Tests;

/// Played with a controller only (ScriptedGamepad): no warps, no setting the current item, no calling our
/// code. The test only reads the game to decide where to steer and what to check.
/// Run it on its own right after loading (`ingame.sh test <save> Controller`) to start from the bed.
static class ControllerTests
{
    public static IEnumerable<InGameTest> Get() =>
        [new("Controller: walk to the Coop, pick the paint bucket, use it and choose swatch 1, controller only", PaintCoop)];

    static bool IsPaintBucket(Item? item) => item?.QualifiedItemId == AlternativeTextures.TOOL_ID_PAINT_BUCKET;

    static IEnumerable<Wait> PaintCoop(TestContext ctx)
    {
        RequirePack(ctx);
        var farm = Game1.getFarm();
        var coop = FarmBuilding(ctx, "Coop");
        var paintable = IPaintable.From(coop);
        var swatch = Swatch(paintable.ModelIdentifier, 1) ?? throw new TestFailedException("Swatch pack has no Coop variation 1");
        if (!Game1.player.Items.Any(IsPaintBucket))
            throw ctx.Skip("No paint bucket in the inventory (InGameContainer/ingame.sh make-save gives one)");

        ScriptedGamepad.Connect(ctx);

        /// Out of the house: walk to the door, then down through it
        if (Game1.currentLocation is FarmHouse house)
        {
            var door = house.warps.FirstOrDefault(warp => warp.TargetName == "Farm") ?? throw new TestFailedException("The farmhouse has no door to the farm");
            foreach (var wait in ScriptedGamepad.WalkTo(ctx, new Point(door.X, door.Y - 1), "the farmhouse door"))
                yield return wait;
            foreach (var wait in ScriptedGamepad.HoldStick(new Vector2(0, -1), () => Game1.currentLocation == farm, "walk out of the door"))
                yield return wait;
        }
        if (Game1.currentLocation != farm)
            throw ctx.Skip($"Starts in the farmhouse or on the farm, not in {Game1.currentLocation.NameOrUniqueName}");
        yield return Wait.Until(() => Context.IsPlayerFree && !Game1.isWarping && !Game1.IsFading(), "the farm to fade in");

        /// Below the Coop, facing it
        var stand = new Point(coop.tileX.Value + coop.tilesWide.Value - 2, coop.tileY.Value + coop.tilesHigh.Value);
        foreach (var wait in ScriptedGamepad.WalkTo(ctx, stand, "the Coop"))
            yield return wait;
        foreach (var wait in ScriptedGamepad.HoldStick(new Vector2(0, 1), () => Game1.player.FacingDirection == Game1.up, "face the Coop"))
            yield return wait;
        yield return Wait.Ticks(20);
        /// After the first stick input, not before: the test doesn't always start in the house
        ctx.True(Game1.options.gamepadControls, "The game switched to controller mode");

        /// The paint bucket, by stepping through the toolbar with the right trigger (the bumpers shift whole rows)
        for (var presses = 0; !IsPaintBucket(Game1.player.CurrentItem); presses++)
        {
            if (presses > 12)
                throw new TestFailedException("Stepped through the whole toolbar without finding the paint bucket (is it in the first row?)");
            foreach (var wait in ScriptedGamepad.Press(Buttons.RightTrigger, afterTicks: 12))
                yield return wait;
        }

        /// The hidden mouse pointer can rest anywhere, also on the toolbar (where Xvfb leaves it); that mustn't matter
        var toolbar = Game1.onScreenMenus.OfType<Toolbar>().FirstOrDefault();
        if (toolbar is not null)
            Game1.setMousePosition(toolbar.xPositionOnScreen + toolbar.width / 2, toolbar.yPositionOnScreen + toolbar.height / 2, ui_scale: true);

        /// Use it: X is the controller's use-tool button
        foreach (var wait in ScriptedGamepad.Press(Buttons.X))
            yield return wait;
        yield return Wait.Until(() => Game1.activeClickableMenu is GridMenu, "the paint bucket menu to open");
        var menu = (GridMenu)Game1.activeClickableMenu;
        yield return Wait.Draws(45);

        /// To swatch 1 with the d-pad, then A
        var target =
            menu.Items.OfType<TextureGridMenuItem>().FirstOrDefault(item => item.TextureIdentifier == swatch.UniqueIdentifierWithoutSeason)
            ?? throw new TestFailedException("The menu doesn't offer swatch 1");
        for (var presses = 0; !ReferenceEquals(menu.FocusedItem, target); presses++)
        {
            if (presses > menu.Items.Count)
                throw new TestFailedException($"Pressed right {presses} times without reaching swatch 1 (focus: {menu.CurrentFocus})");
            foreach (var wait in ScriptedGamepad.Press(Buttons.DPadRight, afterTicks: 20))
                yield return wait;
        }
        yield return Wait.Draws(20);
        foreach (var wait in ScriptedGamepad.Press(Buttons.A))
            yield return wait;
        yield return Wait.Until(() => Game1.activeClickableMenu is null, "the menu to close after choosing");

        ctx.Equal(swatch.UniqueIdentifierWithoutSeason, paintable.TextureIdentifier, "Coop texture after choosing swatch 1 with A");
        yield return Wait.Draws(60);
    }
}
#endif
