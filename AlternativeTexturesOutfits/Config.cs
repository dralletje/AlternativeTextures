using System.Collections.Generic;

namespace AlternativeTexturesOutfits;

/// config.json
public sealed class Config
{
    /// Whether the game's own look is one of the options, on days that no outfit is specially for
    public bool IncludeNormalLook { get; set; } = true;

    /// Names of villagers that always keep their own look
    public List<string> NeverChange { get; set; } = new();

    /// Ids of skins, or of whole packs, that should never be picked
    public List<string> NeverPick { get; set; } = new();
}
