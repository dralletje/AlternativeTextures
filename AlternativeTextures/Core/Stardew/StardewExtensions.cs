using AlternativeTextures.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace AlternativeTextures.Stardew;

public static class MyExtensions
{
    extension(GameLocation location)
    {
        // public int WordCount() =>
        //     str.Split([' ', '.', '?'], StringSplitOptions.RemoveEmptyEntries).Length;
    }

    extension(Farmer player)
    {
        internal WorldTile ActiveTargetTile
        {
            get
            {
                if (Game1.wasMouseVisibleThisFrame)
                {
                    return new WorldTile(Game1.currentLocation, ModHelper.shared.Input.GetCursorPosition().Tile);
                }
                else
                {
                    var toolLoc = player.GetToolLocation();
                    return new WorldTile(Game1.currentLocation, (int)(toolLoc.X / Game1.tileSize), (int)(toolLoc.Y / Game1.tileSize));
                }
            }
        }
    }

    extension(Season season)
    {
        // public static IEnumerable<Season> All()
        // {
        //     yield return Season.Spring;
        //     yield return Season.Summer;
        //     yield return Season.Fall;
        //     yield return Season.Winter;
        // }

        // public static List<Season> All => [Season.Spring, Season.Summer, Season.Fall, Season.Winter];
    }

    extension(ButtonPressedEventArgs e)
    {
        public bool IsMenuPress
        {
            get
            {
                /// A controller button never clicks the HUD, wherever the (hidden) mouse pointer happens to rest
                if (e.Button.TryGetController(out _))
                    return false;
                var screenPixels = e.Cursor.ScreenPixels;
                foreach (var menu in Game1.onScreenMenus)
                {
                    if (menu.isWithinBounds((int)screenPixels.X, (int)screenPixels.Y))
                    {
                        // The player clicked the UI. Bail out and let the vanilla game handle it.
                        return true;
                    }
                }
                return false;
            }
        }
    }
}
