using AlternativeTextures.PatchDrawMod.Patches.StandardObjects;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley.Objects;

namespace AlternativeTextures.PatchDrawMod.Patches.SpecialObjects;

internal class WoodChipperPatch : PatchTemplate
{
    public override void Apply(Harmony harmony) =>
        SpriteSwap.In<WoodChipper>(harmony, nameof(WoodChipper.draw), [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)], ObjectPatch.PartOf);
}
