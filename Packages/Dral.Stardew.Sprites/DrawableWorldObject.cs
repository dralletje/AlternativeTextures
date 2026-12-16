using Microsoft.Xna.Framework;

namespace Dral.Stardew.Sprites;

/// Everything about a thing in the world that decides what it looks like, and nothing else: no position, no textures,
/// no live game object. Anything that depends on the world around it (season, neighbours) is already decided in here.
public closed partial record DrawableWorldObject
{
    /// What parts of the sheet go where, back to front. In pixels of the sheet, from the top left of the tile it stands on, so tall
    /// things start above 0. Not every sheet has all the optional sprites: that's what `sheetSize` is for.
    public abstract IEnumerable<SheetPart> Parts(Point sheetSize);
}
