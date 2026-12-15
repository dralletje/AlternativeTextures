using System.Collections.Generic;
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
    /// `thing` is an Object (also furniture and fences), a TerrainFeature (also large ones, and HoeDirt for its crop), a
    /// Building or a Character. Or a WorldObject from Dral.Stardew.dll, which can also be the wallpaper or floor of a room,
    /// or the mailbox. It's an ArgumentException for anything else.
    IReadOnlyList<ISkin> GetSkins(object thing);

    /// The id of the skin it has, whoever chose it. Also when that isn't in GetSkins because its pack was removed.
    /// "Default" when someone chose one of the game's own looks, and null when nothing was ever chosen. Rooms don't
    /// remember whether their wallpaper and floor were chosen: they always have one, so it's "Default" for those.
    string? GetSkin(object thing);

    /// Choose a skin from GetSkins, "Default" for the game's own look, or null to take back what your mod chose.
    /// False, and nothing changes, when it isn't a skin for this thing.
    ///
    /// Every mod has its own choice. You see the one of the mod that chose last, unless the player chose something: that
    /// goes first. When your mod is removed, its choices don't count anymore.
    bool SetSkin(object thing, string? skinId);

    /// What your mod chose with SetSkin, also when something else goes before it. null for nothing, and for wallpaper and
    /// floors, where the last choice replaces the one before.
    string? GetOwnSkin(object thing);

    /// Like SetSkin, for when the player points at something and says what it should look like. There's one choice of the
    /// player, whichever mod they make it with. With null, the choices of mods count again.
    bool SetPlayerSkin(object thing, string? skinId);

    /// What the player chose, like GetOwnSkin. Everything from before mods had their own choice counts as theirs.
    string? GetPlayerSkin(object thing);

    /// null when there's no such skin (anymore). This looks through all skins, so keep what you get.
    ISkin? GetSkinById(string skinId);

    /// What sort of thing it is, like "Craftable_Chest": things of the same kind have the same skins. Animals get another
    /// one when they grow up. null for what never has skins, like dirt without a crop.
    string? GetKind(object thing);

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
        Texture2D? GetTexture(Season season);

        /// For villagers: their expressions in conversations, 64x64 each. null when the skin doesn't have them, and then they
        /// have their normal ones.
        Texture2D? GetPortrait(Season season);
    }
}
