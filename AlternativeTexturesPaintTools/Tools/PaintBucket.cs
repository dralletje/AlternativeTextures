using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTexturesPaintTools.UI;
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

        /// Something that hangs on a wall is found one tile higher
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
