using AlternativeTextures.Framework;
using AlternativeTextures.PatchDrawMod.Patches.StandardObjects;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;

namespace AlternativeTextures.PatchDrawMod.Patches.SpecialObjects;

internal class ChestPatch : PatchTemplate
{
    internal void Apply(Harmony harmony)
    {
        SpriteSwap.In<Chest>(harmony, nameof(Chest.draw), [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)], SpriteOf);
        /// In a menu
        SpriteSwap.In<Chest>(harmony, nameof(Chest.draw), [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float), typeof(bool)], SpriteOf);
    }

    private static SwappedSprite? SpriteOf(Chest chest, Texture2D sheet, Rectangle area)
    {
        /// The others are gifts, and treasure in the mines
        if (!chest.playerChest.Value)
            return null;

        /// The one next to the color picker is a new chest, that only has the color
        var painted =
            Game1.activeClickableMenu is ItemGrabMenu { sourceItem: Chest opened, chestColorPicker: { } picker } && picker.itemToDrawColored == chest
                ? opened
                : chest;
        if (SkinOf(painted) is not { } skin || sheet != ItemRegistry.GetDataOrErrorItem(chest.QualifiedItemId).GetTexture())
            return null;

        /// The body, and then the lid from closed to open
        var sprite = ObjectPatch.IndexOf(chest, sheet, area) - chest.ParentSheetIndex;
        if (FirstColored(chest) is not { } first)
        {
            /// Only the lid moves, so packs can leave the body out of the other frames of an animation
            return new(sprite == 0 ? skin.UsableTexture() : skin.TextureFor(painted), SpriteAt(sprite));
        }

        /// A chest with a color has another sheet: a row that gets the color, and below that what goes over it
        sprite -= first - chest.ParentSheetIndex;
        var (isOver, column) = (sprite >= 8, sprite % 8);
        if (skin.ColoredTexture is { } colored)
        {
            var frame = skin.CurrentFrame(painted) * skin.TextureWidth * 6;
            var start = frame + (skin.TextureWidth * 6) <= colored.Width ? frame : 0;
            return new(colored, area with { X = start + (column * skin.TextureWidth), Y = (isOver ? 32 : 0) + (area.Y % 32) });
        }

        return new(column == 0 ? skin.UsableTexture() : skin.TextureFor(painted), isOver ? Rectangle.Empty : SpriteAt(column)) { WithoutColor = true };

        Rectangle SpriteAt(int index) => new(index * skin.TextureWidth, 0, 16, 32);
    }

    /// The number of the first sprite that the game uses for a chest with a color. Null when it has none: black means that.
    private static int? FirstColored(Chest chest) =>
        chest.playerChoiceColor.Value == Color.Black
            ? null
            : chest.QualifiedItemId switch
            {
                "(BC)130" => 168,
                "(BC)BigChest" => 312,
                "(BC)232" or "(BC)BigStoneChest" => chest.ParentSheetIndex,
                _ => null,
            };
}
