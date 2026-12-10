using System.Collections.Generic;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Tools;

namespace AlternativeTextures;

public class Commands(AlternativeTextures mod)
{
    readonly IModHelper Helper = mod.Helper;
    readonly IMonitor Monitor = mod.Monitor;

    public void Register()
    {
        Helper.ConsoleCommands.Add(
            "at_paint_shop",
            "Shows the carpenter shop with the paint bucket for sale.\n\nUsage: at_paint_shop",
            callback: (command, args) =>
            {
                var items = new Dictionary<ISalable, ItemStockInformation>()
                {
                    {
                        ItemRegistry.Create<GenericTool>(AlternativeTextures.TOOL_ID_PAINT_BUCKET),
                        new ItemStockInformation(0, 1)
                    },
                    {
                        ItemRegistry.Create<GenericTool>(AlternativeTextures.TOOL_ID_SCISSORS),
                        new ItemStockInformation(0, 1)
                    },
                    {
                        ItemRegistry.Create<GenericTool>(AlternativeTextures.PAINT_BRUSH_EMPTY_ID),
                        new ItemStockInformation(0, 1)
                    },
                    {
                        ItemRegistry.Create<GenericTool>(AlternativeTextures.TOOL_ID_SPRAY_CAN),
                        new ItemStockInformation(0, 1)
                    },
                    {
                        ItemRegistry.Create<GenericTool>(AlternativeTextures.TOOL_ID_CATALOGUE),
                        new ItemStockInformation(0, 1)
                    },
                    { ItemRegistry.Create<GenericTool>(AlternativeTextures.PAINTPAIL), new ItemStockInformation(0, 1) },
                };
                Game1.activeClickableMenu = new ShopMenu("Alternative Textures Debug", items);
            }
        );
    }
}
