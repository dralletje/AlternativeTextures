using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites;

/// Everything about a thing in the world that decides what it looks like, and nothing else: no position, no textures,
/// no live game object. Anything that depends on the world around it (season, neighbours) is already decided in here.
public closed partial record DrawableWorldObject
{
    /// Which parts of the sheet to draw where, back to front. Positions are in sheet pixels (16 to a tile), from the
    /// top left of the tile the thing stands on, so tall things start above 0.
    ///
    /// `sheetSize` is there because not every sheet has all the optional sprites.
    public abstract IEnumerable<SheetPart> Parts(Point sheetSize);
}
