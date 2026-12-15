#if INGAME_TESTS
using System.Collections.Generic;
using System.Linq;
using AlternativeTexturesPaintTools.Tools;
using AlternativeTexturesPaintTools.UI;
using AlternativeTexturesPaintTools.CustomToolMod;
using StardewModdingAPI.Events;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Characters;
using StardewValley.Locations;
using StardewValley.Menus;
using AlternativeTextures.InGameTests;
using static AlternativeTextures.InGameTests.TestHelpers;

namespace AlternativeTexturesPaintTools.InGameTests;

/// Played with a controller only (ScriptedGamepad): no warps, no setting the current item, no calling our
/// code. The test only reads the game to decide where to steer and what to check.
/// Run it on its own right after loading (`ingame.sh test <save> Controller`) to start from the bed.
static class ControllerTests
{
    public static IEnumerable<InGameTest> Get() =>
        [
            new("Controller: walk to the Coop, pick the paint bucket, use it and choose swatch 1, controller only", PaintCoop),
            new("Controller: scissors on the horse in front of the player", ctx => CutInFront(ctx, new Horse(System.Guid.NewGuid(), 0, 0))),
            new("Controller: scissors on the villager in front of the player", ctx => CutInFront(ctx, CreateVillager())),
        ];

    static IEnumerable<Wait> CutInFront(TestContext ctx, NPC npc)
    {
        foreach (var wait in WarpToFarm())
            yield return wait;
        var thing = new WorldObject.Creature(PlaceCreature(ctx, npc));
        var player = Game1.player;
        player.setTileLocation(npc.Tile - new Vector2(0, 1));

        var slot = player.Items.IndexOf(null);
        if (slot < 0)
            throw ctx.Skip("No free inventory slot for the scissors");
        var originalSlot = player.CurrentToolIndex;
        player.Items[slot] = ScissorsTool.CreateItem();
        player.CurrentToolIndex = slot;
        ctx.Defer(() =>
        {
            player.Items[slot] = null;
            player.CurrentToolIndex = originalSlot;
        });

        ScriptedGamepad.Connect(ctx);
        foreach (var wait in ScriptedGamepad.HoldStick(new Vector2(0, -1), () => Game1.options.gamepadControls && player.FacingDirection == Game1.down, "face the creature"))
            yield return wait;
        yield return Wait.Until(() => !Game1.wasMouseVisibleThisFrame, "the mouse pointer to fade out", TimeoutTicks: 60 * 40);

        foreach (var wait in ScriptedGamepad.Press(Buttons.X))
            yield return wait;
        yield return Wait.Until(() => Game1.activeClickableMenu is GridMenu, $"the scissors to open the menu for {npc.Name} at {npc.Tile} (player at {player.Tile})");
        var menu = (GridMenu)Game1.activeClickableMenu;
        yield return Wait.Draws(30);

        var target = menu.Items.OfType<LookMenuItem>().First(item => item.Option.Skin?.PackId is ExamplePackId or VillagerPackId);
        ctx.Equal<WorldObject>(thing, target.Thing, "What the menu is for");
        for (var presses = 0; !ReferenceEquals(menu.FocusedItem, target); presses++)
        {
            if (presses > menu.Items.Count)
                throw new TestFailedException($"Pressed right {presses} times without reaching the skin (focus: {menu.CurrentFocus})");
            foreach (var wait in ScriptedGamepad.Press(Buttons.DPadRight, afterTicks: 20))
                yield return wait;
        }
        foreach (var wait in ScriptedGamepad.Press(Buttons.A))
            yield return wait;
        yield return Wait.Until(() => Game1.activeClickableMenu is null, "the menu to close after choosing");
        yield return Wait.Draws(30);

        ctx.Equal(target.Option.Look, thing.CurrentLook, $"Look of {npc.Name} after choosing it with A");
        ctx.True(npc.Sprite.Texture.Name.Contains(target.Option.Skin!.PackId), $"{npc.Name} is drawn with it, got {npc.Sprite.Texture.Name}");
        ctx.Null(player.mount, "The horse the player is on");
        foreach (var wait in ScriptedGamepad.Disconnect())
            yield return wait;
    }

    static bool IsPaintBucket(Item? item) => item?.QualifiedItemId == ToolIds.TOOL_ID_PAINT_BUCKET;

    static IEnumerable<Wait> PaintCoop(TestContext ctx)
    {
        RequirePack(ctx);
        var farm = Game1.getFarm();
        var coop = FarmBuilding(ctx, "Coop");
        var thing = new WorldObject.Building(coop);
        var swatch =
            thing.LookOptions.FirstOrDefault(option => option.Skin?.PackId == SwatchPackId && option.Look.SkinId.EndsWith("_1"))?.Look
            ?? throw new TestFailedException("Swatch pack has no Coop variation 1");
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

        /// The hidden mouse pointer can rest anywhere, also on the toolbar (where Xvfb leaves it); that mustn't matter.
        /// Putting it there counts as moving the mouse; in controller mode the pointer fades out 4 seconds after that.
        var toolbar = Game1.onScreenMenus.OfType<Toolbar>().FirstOrDefault() ?? throw new TestFailedException("No toolbar on screen");
        /// On a slot: the toolbar's hit area is its slots (isWithinBounds), not its menu rectangle
        var pointer = toolbar.buttons[0].bounds.Center;
        Game1.setMousePosition(pointer.X, pointer.Y, ui_scale: true);
        /// The game sees the move on its next update and restarts its fade timer: wait for that, then for the fade
        yield return Wait.Until(() => Game1.timerUntilMouseFade > 0, "the game to notice the pointer moved");
        /// The fade counts drawn frames, and a busy machine draws far fewer frames than it updates: so this can take many more ticks
        yield return Wait.Until(
            () => Game1.timerUntilMouseFade <= 0 && !Game1.wasMouseVisibleThisFrame,
            "the mouse pointer to fade out",
            TimeoutTicks: 60 * 40
        );
        ctx.True(
            toolbar.isWithinBounds(Game1.getMouseX(ui_scale: true), Game1.getMouseY(ui_scale: true)),
            $"The hidden pointer rests on the toolbar (put at {pointer}, is at {Game1.getMouseX(ui_scale: true)},{Game1.getMouseY(ui_scale: true)}; "
                + $"toolbar at {toolbar.xPositionOnScreen},{toolbar.yPositionOnScreen} {toolbar.width}x{toolbar.height})"
        );
        ctx.Equal(Game1.up, Game1.player.FacingDirection, "Still facing the Coop");

        /// Use it: X is the controller's use-tool button
        var seen = new List<string>();
        void Probe(object? sender, ButtonPressedEventArgs e) =>
            seen.Add(
                $"{e.Button} (menu press: {e.IsMenuPress}, use-tool: {e.Button.IsUseToolButton()}, free: {Context.IsPlayerFree}, tool: {CustomToolGlobal.Current?.GetType().Name ?? "none"}, "
                    + $"pointer visible: {Game1.wasMouseVisibleThisFrame}, target {Game1.player.ActiveTargetTile.X},{Game1.player.ActiveTargetTile.Y} "
                    + $"with [{string.Join(", ", Game1.player.ActiveTargetTile.GetWorldObjects())}], hud: [{string.Join(", ", Game1.hudMessages.Select(m => m.message))}])"
            );
        ctx.Helper.Events.Input.ButtonPressed += Probe;
        ctx.Defer(() => ctx.Helper.Events.Input.ButtonPressed -= Probe);
        foreach (var wait in ScriptedGamepad.Press(Buttons.X))
            yield return wait;
        for (var ticks = 0; ticks < 120 && Game1.activeClickableMenu is null; ticks++)
            yield return Wait.Ticks(1);
        if (Game1.activeClickableMenu is not GridMenu)
            throw new TestFailedException(
                $"Using the paint bucket opened {Game1.activeClickableMenu?.GetType().Name ?? "no menu"} "
                    + $"(holding {Game1.player.CurrentItem?.QualifiedItemId}, free: {Context.IsPlayerFree}, at {Game1.player.TilePoint} facing {Game1.player.FacingDirection}, "
                    + $"target tile {Game1.player.ActiveTargetTile}, pointer visible: {Game1.wasMouseVisibleThisFrame}; "
                    + $"buttons seen: {(seen.Count == 0 ? "none" : string.Join("; ", seen))})"
            );
        var menu = (GridMenu)Game1.activeClickableMenu;
        yield return Wait.Draws(45);

        /// To swatch 1 with the d-pad, then A
        var target =
            menu.Items.OfType<LookMenuItem>().FirstOrDefault(item => item.Option.Look == swatch)
            ?? throw new TestFailedException(
                $"The menu doesn't offer swatch 1 (has {string.Join(", ", menu.Items.OfType<LookMenuItem>().Select(i => i.Option.Look))}; "
                    + $"player at {Game1.player.TilePoint} facing {Game1.player.FacingDirection})"
            );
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

        ctx.Equal(swatch, thing.CurrentLook, "Coop texture after choosing swatch 1 with A");
        yield return Wait.Draws(60);
        foreach (var wait in ScriptedGamepad.Disconnect())
            yield return wait;
    }
}
#endif
