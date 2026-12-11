using System;
using System.Linq;
using AlternativeTextures.CustomToolMod;
using AlternativeTextures.Framework;
using AlternativeTextures.Stardew;
using Incubator;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Tools;

namespace AlternativeTextures.App.Tools;

class SprayCanTool : ICustomTool
{
    internal const string SPRAY_CAN_FLAG = AlternativeTextures.SPRAY_CAN_FLAG;
    internal const string SPRAY_CAN_RADIUS = AlternativeTextures.SPRAY_CAN_RADIUS;
    internal const string ENABLED_SPRAY_CAN_TEXTURES = AlternativeTextures.ENABLED_SPRAY_CAN_TEXTURES;

    private readonly GenericTool tool;

    private SprayCanTool(GenericTool tool)
    {
        this.tool = tool;
    }

    public IDisposable? Start()
    {
        return null;
    }

    public bool OnButtonPressed(ButtonPressedEventArgs e)
    {
        if (e.Button is SButton.MouseRight)
        {
            var tile = Game1.player.ActiveTargetTile;
            return OpenMenu(tile);
        }
        else
        {
            return e.Button is SButton.MouseLeft && false;
        }
    }

    private bool OpenMenu(Tile tile)
    {
        return false;
    }

    public static SprayCanTool? From(IModHelper helper, Tool? tool)
    {
        if (tool is GenericTool genericTool)
        {
            return tool.modData.ContainsKey(AlternativeTextures.SPRAY_CAN_FLAG) ? new SprayCanTool(genericTool) : null;
        }
        else
        {
            return null;
        }
    }
}
