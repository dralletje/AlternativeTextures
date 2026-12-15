using System.Collections.Generic;
using StardewValley;

namespace AlternativeTextures;

/// For other mods: which skins are there for something, and which one does it have?
/// Copy this file into your mod, see README.md next to it. Only add to it: mods have their own copy.
public interface IAlternativeTexturesApi
{
    /// The skins from content packs that are for this thing, in any season: see ISkin.Seasons.
    ///
    /// `thing` is an Object (also furniture and fences), a TerrainFeature (also large ones, and HoeDirt for its crop), a
    /// Building or a Character. It's an ArgumentException for anything else.
    IReadOnlyList<ISkin> GetSkins(object thing);

    /// The id of the skin it has, also when that isn't in GetSkins because its pack was removed.
    /// "Default" when someone chose one of the game's own looks, and null when nothing was ever chosen.
    string? GetSkin(object thing);

    /// Give it a skin from GetSkins, "Default" for the game's own look, or null to forget what was chosen.
    /// False, and nothing changes, when it isn't a skin for this thing.
    bool SetSkin(object thing, string? skinId);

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
    }
}
