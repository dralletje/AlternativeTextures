using Microsoft.Xna.Framework;
using StardewValley;

namespace Dral.Stardew;

public record WorldTile(GameLocation Location, int X, int Y) : Tile(X, Y)
{
    public WorldTile(GameLocation location, Vector2 vector)
        : this(location, (int)vector.X, (int)vector.Y) { }

    public Tile Tile => new(this.X, this.Y);

    public new Vector2 ToVector2()
    {
        return new Vector2(this.X, this.Y);
    }

    public static WorldTile operator +(WorldTile a, Tile b) => new(a.Location, a.X + b.X, a.Y + b.Y);

    public static WorldTile operator -(WorldTile a, Tile b) => new(a.Location, a.X - b.X, a.Y - b.Y);

    public static WorldTile operator -(WorldTile a) => new(a.Location, -a.X, -a.Y);
}
