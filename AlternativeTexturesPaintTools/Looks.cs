using System.Collections.Generic;
using System.Linq;
using AlternativeTextures;
using StardewValley;
using StardewValley.Characters;
using StardewValley.Internal;
using StardewValley.Objects;

namespace AlternativeTexturesPaintTools;

closed record Look
{
    public sealed record Skin(string Id) : Look;

    /// `Which` is for what has several in the game: buildings ("Log Cabin"), wallpaper, floors, pets (their breeds) and some animals
    public sealed record OfGame(string? Which = null) : Look;

    /// What the API calls every look of the game
    public const string Default = "Default";

    /// As the API knows it
    public string SkinId => this switch
    {
        Skin(var id) => id,
        OfGame => Default,
    };
}

/// One of the looks to choose from
record LookOption(Look Look, string Name)
{
    /// null for the game's own looks, and when its pack was removed
    public IAlternativeTexturesApi.ISkin? Skin { get; init; }
    public string? HoverText { get; init; }
}

static class Looks
{
    extension(WorldObject thing)
    {
        public Look CurrentLook =>
            Mod.Skins.GetSkin(thing) is { } id and not Look.Default ? new Look.Skin(id) : new Look.OfGame(thing.CurrentGameLook);

        string? CurrentGameLook =>
            thing switch
            {
                WorldObject.Building(var building) => building.skinId.Value is { Length: > 0 } skin ? skin : null,
                WorldObject.Creature(Pet pet) => pet.whichBreed.Value,
                WorldObject.Creature(FarmAnimal animal) => animal.skinID.Value is { Length: > 0 } skin ? skin : null,
                WorldObject.Wallpaper(var location, var room) => location.GetWallpaper(room)?.Variant.ToString(),
                WorldObject.Floor(var location, var room) => location.GetFloor(room)?.Variant.ToString(),
                _ => null,
            };

        public void Apply(Look look)
        {
            if (!Mod.Skins.SetSkin(thing, look.SkinId, SkinPriority.Player) || look is not Look.OfGame(var gameLook))
                return;

            switch (thing)
            {
                case WorldObject.Building(var building):
                    building.skinId.Value = gameLook;
                    break;
                case WorldObject.Creature(Pet pet) when gameLook is { } breed:
                    pet.whichBreed.Value = breed;
                    break;
                case WorldObject.Creature(FarmAnimal animal):
                    animal.skinID.Value = gameLook;
                    break;
                case WorldObject.Wallpaper(var location, var room):
                    location.SetWallpaper(gameLook ?? "0", room);
                    break;
                case WorldObject.Floor(var location, var room):
                    location.SetFloor(gameLook ?? "0", room);
                    break;
            }
        }

        /// Rooms always have a wallpaper and a floor, so there's nothing to go back to
        public bool CanUnchoose => thing is not (WorldObject.Wallpaper or WorldObject.Floor);

        /// Back to what it would look like if the player had never chosen anything
        public void Unchoose() => Mod.Skins.SetSkin(thing, null, SkinPriority.Player);

        /// The game's own looks first, then the skins for this season
        public IEnumerable<LookOption> LookOptions =>
            thing.GameLooks.Concat(
                Mod.Skins.GetSkins(thing)
                    .Where(skin => skin.Seasons.Contains(Game1.currentLocation.GetSeason()))
                    .Select(skin =>
                    {
                        var number = $"{skin.PackId} #{skin.Id[(skin.Id.LastIndexOf('_') + 1)..]}";
                        return new LookOption(new Look.Skin(skin.Id), skin.Name ?? number) { Skin = skin, HoverText = number };
                    })
            );

        IEnumerable<LookOption> GameLooks =>
            thing switch
            {
                WorldObject.Wallpaper => RoomLooks("ALL_ITEMS (WP)"),
                WorldObject.Floor => RoomLooks("ALL_ITEMS (FL)"),
                WorldObject.Building(var building) =>
                [
                    new(new Look.OfGame(), "Default"),
                    .. building.GetData()?.Skins.Select(skin => new LookOption(new Look.OfGame(skin.Id), skin.Id)) ?? [],
                ],
                WorldObject.Creature(Pet pet) when pet.GetPetData()?.Breeds is { Count: > 0 } breeds =>
                    breeds.Select(breed => new LookOption(new Look.OfGame(breed.Id), $"Default #{breed.Id}")),
                WorldObject.Creature(FarmAnimal animal) =>
                [
                    new(new Look.OfGame(), "Default"),
                    .. animal.GetAnimalData()?.Skins?.Select(skin => new LookOption(new Look.OfGame(skin.Id), skin.Id)) ?? [],
                ],
                _ => [new(new Look.OfGame(), "Default")],
            };
    }

    static IEnumerable<LookOption> RoomLooks(string query) =>
        ItemQueryResolver
            .TryResolve(query, context: null)
            .Select(result => result.Item)
            .OfType<Wallpaper>()
            /// Those with a set are from mods
            .Where(item => string.IsNullOrEmpty(item.setId.Value))
            .Select(item => new LookOption(new Look.OfGame(item.ParentSheetIndex.ToString()), $"Default #{item.ParentSheetIndex}"));
}
