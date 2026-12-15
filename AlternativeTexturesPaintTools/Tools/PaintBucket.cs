using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTexturesPaintTools.UI;
using AlternativeTexturesPaintTools.CustomToolMod;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace AlternativeTexturesPaintTools.Tools;

class PaintBucketTool(IModHelper Helper) : ICustomTool
{
    public IDisposable? Start()
    {
        return null;
    }

    public IEnumerator<bool> OnButton(ButtonPressedEventArgs e)
    {
        if (e.Button.IsUseToolButton())
        {
            Helper.Input.Suppress(e.Button);
            OnUse();
            yield return false;
        }
    }

    private void OnUse()
    {
        var tile = Game1.player.ActiveTargetTile;
        var objects = tile.GetWorldObjects().ToList();

        /// If you stand before a wall with something on it and you try to use this,
        /// it will only find the wall, not the item.
        /// So a small fix to check on tile above if standing in front of a wall:
        if (objects.Count > 0 && objects.All(x => x is WorldObject.Wallpaper))
        {
            objects = [.. (tile with { Y = tile.Y - 1 }).GetWorldObjects()];
        }

        foreach (var thing in objects)
        {
            if (Mod.Skins.GetKind(thing) is not { } kind)
                continue;

            LookMenu.Open(thing, kind[(kind.IndexOf('_') + 1)..], Helper.Translation.Get("tools.name.paint_bucket"));
            return;
        }
    }

    ////////////////////////////////////////////

    public static Item CreateItem()
    {
        return ItemRegistry.Create(ToolIds.TOOL_ID_PAINT_BUCKET);
    }
}
