using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Objects;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class FishTankFurniturePatch : PatchTemplate
{
    /// Only the glass: the game draws the tank itself like any other furniture, see FurniturePatch
    internal void Apply(Harmony harmony) =>
        SpriteSwap.In<FishTankFurniture>(
            harmony,
            nameof(FishTankFurniture.draw),
            [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)],
            /// Its plants and bubbles are on another sheet
            (tank, sheet, area) =>
                sheet == ItemRegistry.GetDataOrErrorItem(tank.QualifiedItemId).GetTexture() && SkinOf(tank) is { } skin
                    ? new(skin.TextureFor(tank), area with { X = area.X - tank.defaultSourceRect.X, Y = 0 })
                    : null
        );
}
