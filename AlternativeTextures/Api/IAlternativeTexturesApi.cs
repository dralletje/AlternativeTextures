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
    /// The skins from content packs that are for this thing, in any season: see ISkin.Seasons.
    ///
    /// The game's own objects, furniture, fences, terrain features (HoeDirt is for its crop), buildings and characters become
    /// a WorldObject by themselves. Make one for the wallpaper or floor of a room, or for the mailbox.
    IReadOnlyList<ISkin> GetSkins(WorldObject thing);

    /// What it looks like now for this player, whoever chose that: the id of a skin, also when that isn't in GetSkins because its pack was
    /// removed. "Default" when one of the game's own looks was chosen, and null when nothing was. Rooms always have a
    /// wallpaper and floor without remembering whether those were chosen, so it's "Default" for those.
    string? GetSkin(WorldObject thing);

    /// Choose a skin from GetSkins, "Default" for the game's own look, or null to take back what your mod chose.
    /// False, and nothing changes, when it isn't a skin for this thing.
    ///
    /// Every mod has one choice for each thing. The one with the highest priority is shown, and of those the last one. When
    /// your mod is removed, its choices don't count anymore. Rooms only have one wallpaper and floor: the last choice.
    bool SetSkin(WorldObject thing, string? skinId, SkinPriority priority = SkinPriority.Automatic);

    /// Like SetSkin, but only the player at this computer sees it. Nothing is saved or sent to other players, and it goes
    /// before everything from SetSkin. With null, they see what everyone sees again.
    ///
    /// The game sometimes makes a new object for a thing: when you load a save, place an item again, or, as a guest in
    /// someone's game, enter a location. Set it again then. False for wallpaper and floors, which the game always shares.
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
