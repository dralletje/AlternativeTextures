using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using Object = StardewValley.Object;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class ObjectPatch : PatchTemplate
{
    public override void Apply(Harmony harmony)
    {
        SpriteSwap.In<Object>(harmony, nameof(Object.draw), [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)], SpriteOf);
        harmony.Patch(
            AccessTools.Method(typeof(Object), nameof(Object.DayUpdate), null),
            postfix: new HarmonyMethod(GetType(), nameof(DayUpdatePostfix))
        );
        harmony.Patch(
            AccessTools.Method(typeof(Object), nameof(Object.rot), null),
            postfix: new HarmonyMethod(GetType(), nameof(RotPostfix))
        );
    }

    internal static SwappedSprite? SpriteOf(Object item, Texture2D sheet, Rectangle area)
    {
        if (SkinOf(item) is not { } skin)
            return null;

        Rectangle Part(int index) => new(index * skin.TextureWidth, 0, skin.TextureWidth, skin.TextureHeight);

        /// What the game doesn't have with the other items
        switch (item.QualifiedItemId)
        {
            case "(O)590":
                return sheet == Game1.mouseCursors && area.Y == 32 ? new(skin.TextureFor(item), area with { X = area.X - 368, Y = 0 }) : null;
            case "(O)SeedSpot":
                return sheet == Game1.mouseCursors_1_6 ? new(skin.TextureFor(item), Part(0)) : null;
            /// The thread of a loom, which doesn't move with an animation
            case "(BC)17" when sheet == Game1.objectSpriteSheet && area == Game1.getSourceRectForStandardTileSheet(sheet, 435, 16, 16):
                return new(skin.UsableTexture(), new(32, 0, 16, 16));
        }

        var data = ItemRegistry.GetDataOrErrorItem(item.QualifiedItemId);
        if (sheet != data.GetTexture())
            return null;

        var painted = item.modData.TryGetValue(ModDataKeys.ALTERNATIVE_TEXTURE_SHEET_ID, out var id) && int.TryParse(id, out var number) ? number : (int?)null;
        var index = IndexOf(item, sheet, area);

        /// What a sprinkler has on it is in the same sheet
        if (!item.bigCraftable.Value && index != data.SpriteIndex)
            return null;
        /// So is a machine that another machine made
        if (item.heldObject.Value is { } held && held.QualifiedItemId != item.QualifiedItemId && area == ItemRegistry.GetDataOrErrorItem(held.QualifiedItemId).GetSourceRect())
            return null;

        index -= painted ?? (item.bigCraftable.Value ? item.ParentSheetIndex : data.SpriteIndex);

        /// The frames of an animation are instead of the game's own. Only the body and hand of an auto-petter are in every frame.
        if (skin.Animation is not null && item.QualifiedItemId != "(BC)272")
            index = 0;
        /// Most packs only have the first sprite of things like mannequins, which have one for each direction
        else if (index < 0 || (index + 1) * skin.TextureWidth > skin.TextureRaw.Width)
            index = 0;

        return new(skin.TextureFor(item), Part(index));
    }

    /// For what the game draws in parts, each from some place in one of its sprites
    internal static SwappedSprite? PartOf(Object item, Texture2D sheet, Rectangle area) =>
        IsSheetOf(item, sheet) && SkinOf(item) is { } skin
            ? new(skin.TextureFor(item), new(((IndexOf(item, sheet, area) - item.ParentSheetIndex) * 16) + (area.X % 16), area.Y % 32, area.Width, area.Height))
            : null;

    /// The number of a sprite in the game's sheet
    internal static int IndexOf(Object item, Texture2D sheet, Rectangle area) =>
        (area.Y / (item.bigCraftable.Value ? 32 : 16) * (sheet.Width / 16)) + (area.X / 16);

    internal static void DayUpdatePostfix(Object __instance)
    {
        if (SkinOf(__instance) is not null && __instance.modData.ContainsKey(ModDataKeys.ALTERNATIVE_TEXTURE_SHEET_ID))
            __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_SHEET_ID] = __instance.ParentSheetIndex.ToString();
    }

    internal static void RotPostfix(Object __instance)
    {
        if (!__instance.modData.ContainsKey(ModDataKeys.ALTERNATIVE_TEXTURE_NAME))
            return;
        __instance.modData[ModDataKeys.ALTERNATIVE_TEXTURE_VARIATION] = "-1";
        Choices.Forget(__instance.modData);
    }
}
