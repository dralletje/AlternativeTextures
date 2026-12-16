using System.Collections.Generic;
using Dral.Stardew;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AlternativeTextures;

/// For other mods: which skins are there for something, and which one does it have?
/// Copy this file into your mod, see README.md next to it. Only add to it: mods have their own copy.
public interface IAlternativeTexturesApi
{
    /// The skins from content packs for this thing, in any season (see ISkin.Seasons). HoeDirt is for its crop.
    /// Most things of the game become a WorldObject by themselves. Make one for a room's wallpaper or floor, or the mailbox.
    IReadOnlyList<ISkin> GetSkins(WorldObject thing);

    /// The id of the skin this player sees, also when its pack was removed. "Default" is a look of the game that was chosen, and null
    /// is when nothing was. Rooms don't remember whether someone chose what they have, so for those it's never null.
    string? GetSkin(WorldObject thing);

    /// Choose a skin from GetSkins, "Default", or null to take back your mod's choice. False when it isn't a skin for this thing.
    /// Every mod has one choice, as long as it's installed. The highest priority is shown, and of those the last. Rooms only have the last.
    bool SetSkin(WorldObject thing, string? skinId, SkinPriority priority = SkinPriority.Automatic);

    /// Like SetSkin, but only this player sees it, and it goes before everything from SetSkin. Not for wallpaper and floors.
    /// Nothing is saved. Set it again when the game makes a new object: after loading, placing an item, or a guest entering a location.
    bool SetLocalSkin(WorldObject thing, string? skinId);

    /// null when there's no such skin (anymore). This looks through all skins, so keep what you get.
    ISkin? GetSkinById(string skinId);

    /// What sort of thing it is, like "Craftable_Chest": things of the same kind have the same skins. Animals get another
    /// one when they grow up. null for what never has skins, like dirt without a crop.
    string? GetKind(WorldObject thing);

    public interface ISkin
    {
        /// The same every time the game starts, so you can save it
        string Id { get; }

        /// The unique id of the content pack it's from
        string PackId { get; }

        /// Not all packs name their skins
        string? Name { get; }

        IReadOnlyList<string> Keywords { get; }

        /// In other seasons, the thing has its normal look
        IReadOnlyList<Season> Seasons { get; }

        /// The size of one sprite in the texture, which often has more of them
        Point SpriteSize { get; }

        /// null in seasons it isn't for. It's the one that everything with this skin is drawn with, so don't change it.
        /// For an animated skin this is the whole image, which starts with the first frame.
        Texture2D? GetTexture(Season season);

        /// The same as GetTexture, but of an animated skin only the frame that this thing shows right now. Ask again each time
        /// you draw it. Sprites are in the same place as in GetTexture.
        Texture2D? GetCurrentTexture(WorldObject thing, Season season);

        bool IsAnimated { get; }

        /// For villagers: their expressions in conversations, 64x64 each. null when the skin doesn't have them, and then they
        /// have their normal ones.
        Texture2D? GetPortrait(Season season);
    }
}

public enum SkinPriority
{
    /// Your mod chose it
    Automatic = 0,

    /// The player chose it, with a tool or a menu of your mod. Use this to take such a choice back as well: that also
    /// takes back what was chosen before Alternative Textures remembered who did.
    Player = 100,
}
