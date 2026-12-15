using Dral.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AlternativeTexturesPaintTools.UI;

record LookMenuItem(WorldObject Thing, LookOption Option) : GridMenu.Item
{
    public string? DisplayName => Option.Name;
    public string? HoverText => Option.HoverText;

    public void Draw(SpriteBatch batch, Rectangle destinationRect)
    {
        if (Option.PreviewOn(Thing) is { } drawableTexture)
        {
            var littleInset =
                destinationRect
                - new Padding()
                {
                    Top = 4,
                    Bottom = 0,
                    Left = 8,
                    Right = 8,
                };
            var rectangle = littleInset.FitInside(new Rectangle(0, 0, drawableTexture.Width, drawableTexture.Height));
            batch.Draw(
                drawableTexture,
                rectangle,
                Color.White,
                0f,
                new Vector2(0, 0),
                SpriteEffects.None,
                0f
            );
        }
    }
}
