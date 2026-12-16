using AlternativeTextures.Framework;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AlternativeTextures.PatchDrawMod.Patches.StandardObjects;

internal class FencePatch : PatchTemplate
{
    /// In the game's sheet, gates are below the fence. In a skin for a gate they're at the top.
    private const int GateStart = 128;

    /// How many pieces of fence are next to each other
    private const int PiecesPerRow = 3;

    public override void Apply(Harmony harmony) =>
        SpriteSwap.In<Fence>(harmony, nameof(Fence.draw), [typeof(SpriteBatch), typeof(int), typeof(int), typeof(float)], SpriteOf);

    private static SwappedSprite? SpriteOf(Fence fence, Texture2D sheet, Rectangle area)
    {
        if (sheet != fence.fenceTexture.Value || SkinOf(fence) is not { } skin)
            return null;

        /// Fences of other mods can have a wider sheet
        if (area.Width == Fence.fencePieceWidth && area.Height == Fence.fencePieceHeight)
        {
            var piece = (area.Y / area.Height * (sheet.Width / area.Width)) + (area.X / area.Width);
            area.Location = new(piece % PiecesPerRow * area.Width, piece / PiecesPerRow * area.Height);
        }

        if (fence.isGate.Value)
        {
            /// A gate that's about to break is a piece of fence in the game, which a skin for a gate doesn't have
            if (area.Y < GateStart)
                area.Location = new(32, GateStart + 32);
            area.Y -= GateStart;
        }
        return new(skin.TextureFor(fence), area);
    }
}
