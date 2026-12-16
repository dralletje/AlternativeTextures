using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace AlternativeTexturesPaintTools;

public static class MyExtensions
{
    extension(Farmer player)
    {
        internal WorldTile ActiveTargetTile
        {
            get
            {
                if (Game1.wasMouseVisibleThisFrame)
                {
                    return new WorldTile(Game1.currentLocation, Mod.Helper.Input.GetCursorPosition().Tile);
                }
                else
                {
                    var toolLoc = player.GetToolLocation();
                    return new WorldTile(Game1.currentLocation, (int)(toolLoc.X / Game1.tileSize), (int)(toolLoc.Y / Game1.tileSize));
                }
            }
        }
    }
}
