using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework.Graphics;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class ResourceClumpPatch : PatchTemplate
{
    public override void Apply(Harmony harmony) =>
        SpriteSwap.In<ResourceClump>(
            harmony,
            nameof(ResourceClump.draw),
            [typeof(SpriteBatch)],
            (clump, _, area) => SkinOf(clump) is { } skin ? new(skin.TextureFor(clump), area with { X = 0, Y = 0 }) : null
        );
}
