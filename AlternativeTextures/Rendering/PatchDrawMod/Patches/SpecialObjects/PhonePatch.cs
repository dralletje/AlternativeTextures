using AlternativeTextures.PatchDrawMod.Patches.StandardObjects;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley.Objects;

namespace AlternativeTextures.PatchDrawMod.Patches.SpecialObjects;

internal class PhonePatch : PatchTemplate
{
    /// Only the handset: the game draws the phone itself like any other object, see ObjectPatch
    public override void Apply(Harmony harmony) =>
        SpriteSwap.In<Phone>(harmony, nameof(Phone.draw), [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)], ObjectPatch.PartOf);
}
