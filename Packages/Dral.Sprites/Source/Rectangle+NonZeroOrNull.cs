using Microsoft.Xna.Framework;

namespace Dral.Sprites;

public static partial class RectangleExtensions
{
    extension(Rectangle rectangle)
    {
        public Rectangle? NonZeroOrNull() => rectangle == Rectangle.Empty ? null : rectangle;
    }
}
