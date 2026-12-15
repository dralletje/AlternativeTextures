using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures;
using StardewValley;

namespace AlternativeTexturesOutfits;

/// Packs say which days an outfit is for with keywords, like "Daily:Rain". See README.md.
static class Tags
{
    /// So that a keyword that's just for searching, like "Winter", doesn't count
    const string Prefix = "Daily:";

    public const string Never = "Never";

    static readonly Dictionary<string, Func<GameLocation, bool>> Days = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Rain"] = location => location.IsRainingHere(),
        ["Snow"] = location => location.IsSnowingHere(),
        ["Wind"] = location => location.IsDebrisWeatherHere(),
        ["Sun"] = location => !location.IsRainingHere() && !location.IsSnowingHere() && !location.IsDebrisWeatherHere(),
        ["Festival"] = _ => Utility.isFestivalDay(),
    };

    public static List<string> Of(IAlternativeTexturesApi.ISkin skin) =>
        skin.Keywords.Where(keyword => keyword.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase)).Select(keyword => keyword[Prefix.Length..].Trim()).ToList();

    public static bool IsKnown(string tag) => Days.ContainsKey(tag) || IsNever(tag);

    public static bool IsNever(string tag) => tag.Equals(Never, StringComparison.OrdinalIgnoreCase);

    /// What the weather is like depends on where they are: it can rain in the valley and not on the island
    public static bool IsToday(string tag, GameLocation location) => Days.TryGetValue(tag, out var isToday) && isToday(location);

    public static string Known => string.Join(", ", Days.Keys.Append(Never).Select(tag => Prefix + tag));
}
