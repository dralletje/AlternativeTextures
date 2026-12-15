using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTexturesPaintTools.CustomToolMod;
using AlternativeTexturesPaintTools.UI;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;

namespace AlternativeTexturesPaintTools.Tools;

/// The paint bucket for creatures
class ScissorsTool(IModHelper Helper) : ICustomTool
{
    public IDisposable? Start() => null;

    public IEnumerator<bool> OnButton(ButtonPressedEventArgs e)
    {
        if (e.Button.IsUseToolButton())
        {
            Helper.Input.Suppress(e.Button);
            var target = Game1.wasMouseVisibleThisFrame ? Helper.Input.GetCursorPosition().AbsolutePixels : Game1.player.GetToolLocation();
            if (CreatureAt(Game1.currentLocation, target.ToPoint()) is { } creature)
                LookMenu.Open(new WorldObject.Creature(creature), creature.displayName, Helper.Translation.Get("tools.name.scissors"));
            yield return false;
        }
    }

    /// The creature at this point, or else the nearest one on the same tile: they move, so they're easy to miss
    internal static Character? CreatureAt(GameLocation location, Point point)
    {
        var tile = new Rectangle(point.X / Game1.tileSize * Game1.tileSize, point.Y / Game1.tileSize * Game1.tileSize, Game1.tileSize, Game1.tileSize);
        Character[] creatures = [.. location.animals.Values, .. location.characters.Where(character => !character.IsInvisible)];
        return creatures
            .Where(creature => creature.Sprite is not null)
            .Select(creature => (creature, area: AreaOf(creature)))
            .Where(x => x.area.Intersects(tile))
            .OrderByDescending(x => x.area.Contains(point))
            .ThenBy(x => Vector2.DistanceSquared(x.area.Center.ToVector2(), point.ToVector2()))
            .Select(x => x.creature)
            .FirstOrDefault();
    }

    static Rectangle AreaOf(Character creature)
    {
        /// The game has this one for petting them
        if (creature is FarmAnimal animal)
            return animal.GetCursorPetBoundingBox();

        /// Bounding boxes are only about where they stand, and people also click on their heads
        var feet = creature.GetBoundingBox();
        var height = Math.Max(feet.Height, creature.Sprite.SpriteHeight * Game1.pixelZoom * 3 / 4);
        return new(feet.X, feet.Bottom - height, feet.Width, height);
    }

    public static Item CreateItem() => ItemRegistry.Create(ToolIds.TOOL_ID_SCISSORS);
}
