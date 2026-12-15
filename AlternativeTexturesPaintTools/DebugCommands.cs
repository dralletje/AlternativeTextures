#if DEBUG
using System.Collections.Generic;
using AlternativeTexturesPaintTools.UI;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Menus;
using StardewValley.Tools;

namespace AlternativeTexturesPaintTools;

class DebugCommands(IModHelper Helper)
{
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
                        ItemRegistry.Create<GenericTool>(ToolIds.TOOL_ID_PAINT_BUCKET),
                        new ItemStockInformation(0, 1)
                    },
                    {
                        ItemRegistry.Create<GenericTool>(ToolIds.TOOL_ID_SCISSORS),
                        new ItemStockInformation(0, 1)
                    },
                    {
                        ItemRegistry.Create<GenericTool>(ToolIds.PAINT_BRUSH_EMPTY_ID),
                        new ItemStockInformation(0, 1)
                    },
                    {
                        ItemRegistry.Create<GenericTool>(ToolIds.TOOL_ID_SPRAY_CAN),
                        new ItemStockInformation(0, 1)
                    },
                    {
                        ItemRegistry.Create<GenericTool>(ToolIds.TOOL_ID_CATALOGUE),
                        new ItemStockInformation(0, 1)
                    },
                    { ItemRegistry.Create<GenericTool>(ToolIds.PAINTPAIL), new ItemStockInformation(0, 1) },
                };
                Game1.activeClickableMenu = new ShopMenu("Alternative Textures Debug", items);
            }
        );
        Helper.ConsoleCommands.Add(
            "at_debug_gridmenu",
            "Opens a GridMenu filled with assorted game sprites, to test the GridMenu UI.\n\nUsage: at_debug_gridmenu",
            this.DebugGridMenu
        );
    }

    record AnyGridItem(string? Title, ISprite Sprite) : GridMenu.Item, IDraw
    {
        public AnyGridItem(ISprite Sprite) : this(null, Sprite) { }

        public string? DisplayName => Title;
        public string? HoverText { get; init; }
        void IDraw.Draw(SpriteBatch spriteBatch, Rectangle destinationRect)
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

            var Width = Sprite.Width * Game1.pixelZoom;
            var Height = Sprite.Height * Game1.pixelZoom;

            var x = new Rectangle(
                (littleInset.X + (littleInset.Width / 2)) - (Width / 2),
                (littleInset.Y + (littleInset.Height / 2)) - (Height / 2),
                Width,
                Height
            );

            Sprite.Draw(spriteBatch, x);
        }
    }

    private void DebugGridMenu(string command, string[] args)
    {
        List<GridMenu.Item> xs = [
            new AnyGridItem(Game1.mouseCursors_1_6.Clip(new(498, 368, 13, 9))),
            new AnyGridItem("Clock small hand", Game1.mouseCursors.Clip(Town.hourHandSource)),
            new AnyGridItem("Clock big hand", Game1.mouseCursors.Clip(Town.minuteHandSource)),
            new AnyGridItem("Clock Nub", Game1.mouseCursors.Clip(Town.clockNub)),
            new AnyGridItem("Text Balloon", Game1.mouseCursors.Clip(new(141, 465, 20, 24))),
            new AnyGridItem("Under construction Sign", Game1.mouseCursors.Clip(new(367, 309, 16, 15))),
            new AnyGridItem("", Game1.mouseCursors2.Clip(new(96, 48, 16, 16))),
            new AnyGridItem("", Game1.mouseCursors2.Clip(new(80, 48, 16, 16))),
            new AnyGridItem("", Game1.mouseCursors2.Clip(new(64, 48, 16, 16))),
            new AnyGridItem("", Game1.mouseCursors2.Clip(new(64, 64, 16, 16))),
            new AnyGridItem("", Game1.mouseCursors2.Clip(new(96, 64, 16, 16))),
            new AnyGridItem("", Game1.mouseCursors2.Clip(new(80, 64, 16, 16))),
        ];
        var gridMenu = new GridMenu(
            xs,
            new(rows: 3, columns: 5),
            uiTitle: "Textures"
        );

        Game1.activeClickableMenu = gridMenu;
    }
}
#endif
