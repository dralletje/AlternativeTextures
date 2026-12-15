using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AlternativeTexturesPaintTools.UI;

/// Only there when the player chose something. Default is a choice too: then other mods can't give it another look.
record NoChoiceMenuItem : GridMenu.Item
{
    public string? DisplayName => "No choice";
    public string? HoverText => "Other mods may choose";

    /// The game's red cross
    static readonly Rectangle Cross = new(337, 494, 12, 12);

    public void Draw(SpriteBatch batch, Rectangle destinationRect)
    {
        var size = new Point(Cross.Width * Game1.pixelZoom, Cross.Height * Game1.pixelZoom);
        batch.Draw(Game1.mouseCursors, new Rectangle(destinationRect.Center - new Point(size.X / 2, size.Y / 2), size), Cross, Color.White);
    }
}
