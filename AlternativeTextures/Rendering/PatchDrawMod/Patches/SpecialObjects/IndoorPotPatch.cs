using AlternativeTextures.PatchDrawMod.Patches.StandardObjects;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley.Objects;

namespace AlternativeTextures.PatchDrawMod.Patches.SpecialObjects;

internal class IndoorPotPatch : PatchTemplate
{
    public override void Apply(Harmony harmony) =>
        SpriteSwap.In<IndoorPot>(harmony, nameof(IndoorPot.draw), [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)], ObjectPatch.PartOf);
}
