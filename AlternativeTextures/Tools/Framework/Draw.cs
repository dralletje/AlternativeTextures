using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.App.UI;
using Dral.Sprites;
using Dral.Stardew.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace AlternativeTextures.Framework.Paintable;

static class DrawPaintable
{
    /// Textures of plants that just started growing are hard to tell apart, so show those grown
    static DrawableWorldObject ForChoosing(DrawableWorldObject drawable) =>
        drawable switch
        {
            DrawableWorldObject.FruitTree tree => tree with { GrowthStage = DrawableWorldObject.FruitTree.FullGrown },
            DrawableWorldObject.Crop crop => crop with { AllStages = true },
            _ => drawable,
        };

    public static ISprite? PreviewTexture(UniqueTextureIdentifier textureIdentifier, WorldObject? MaybeRelated)
    {
        /// The kinds of things that have a description. The rest of this method is for the ones that don't have one yet.
        if (MaybeRelated is { } related && DrawableWorldObject.From(related) is { } drawable)
        {
            /// When the texture isn't there (most likely its pack was removed), the game draws its own too
            var sheet =
                !textureIdentifier.IsDefault && AlternativeTextures.textureManager.GetTexture(textureIdentifier) is { } model
                    ? new Sheet(model.Texture)
                    : drawable.GameSheet(Game1.currentLocation);
            return sheet is null ? null : ForChoosing(drawable).Sprite(sheet);
        }

        switch (textureIdentifier)
        {
            case { ForModel: { Type: TextureType.Decoration, String: "Wallpaper" } }:
                {
                    if (textureIdentifier.IsDefault)
                    {
                        var which = textureIdentifier.Variation;
                        return Game1.content.Load<Texture2D>("Maps\\walls_and_floors").Clip(new Rectangle(which % 16 * 16, which / 16 * 48, 16, 48));
                    }
                    else
                    {
                        var textureModel = AlternativeTextures.textureManager.GetTexture(textureIdentifier);
                        if (textureModel?.Texture is { } texture)
                        {
                            return texture.Clip(new()
                            {
                                X = 0,
                                Y = 0,
                                Width = 16,
                                Height = 48,
                            });
                        }
                        else
                        {
                            return null;
                        }
                    }
                }

            case { ForModel: { Type: TextureType.Decoration, String: "Floor" } }:
                {
                    if (textureIdentifier.IsDefault)
                    {
                        var which = textureIdentifier.Variation;
                        return Game1.content.Load<Texture2D>("Maps\\walls_and_floors").Clip(new Rectangle(which % 8 * 32, 336 + (which / 8 * 32), 32, 32));
                    }
                    else
                    {
                        var textureModel = AlternativeTextures.textureManager.GetTexture(textureIdentifier);
                        if (textureModel?.Texture is { } texture)
                        {
                            return texture.Clip(new()
                            {
                                X = 0,
                                Y = 0,
                                Width = 32,
                                Height = 32,
                            });
                        }
                        else
                        {
                            return null;
                        }
                    }
                }

            case { ForModel: { Type: TextureType.Building } buildingModel, Variation: -1, Owner: var skinId }:
                {
                    if (PaintBucketMenuData.GetBuildingData(buildingModel) is not { } buildingData)
                        return null;

                    var maybeTextureName =
                        skinId == AlternativeTextures.DEFAULT_OWNER
                            ? buildingData.Texture
                            : (
                                PaintBucketMenuData.GetBuildingSkinData(buildingData, skinId) is { } skin
                                    ? skin.Texture
                                    : null
                            );

                    if (maybeTextureName is not { } textureName)
                        return null;

                    var texture = ModHelper.shared.GameContent.Load<Texture2D>(textureName);

                    /// .SeasonOffset ???
                    /// .DrawOffset ???
                    /// .DrawPosition ???
                    /// FRAMES????
                    List<ClippableSprite> layers =
                    [
                        texture.Clip(buildingData.SourceRect.NonZeroOrNull() ?? texture.Bounds),
                    .. buildingData
                        .DrawLayers?.Where(x => x.DrawInBackground is false)
                        .Select(x =>
                            (
                                x.Texture is { } textureName
                                    ? ModHelper.shared.GameContent.Load<Texture2D>(textureName)
                                    : texture
                            )
                                .Clip(
                                    x.SourceRect.NonZeroOrNull()
                                        ?? buildingData.SourceRect.NonZeroOrNull()
                                        ?? texture.Bounds
                                )
                                .Translate(x.DrawPosition)
                        )
                        ?? [],
                ];

                    return new ClippableSprite(layers);
                }

            default:
                {
                    if (textureIdentifier.IsDefault)
                    {
                        return TextureHelper.GetDefault(textureIdentifier.ForModel, MaybeRelated);
                    }
                    else
                    {
                        var textureModel = AlternativeTextures.textureManager.GetTexture(textureIdentifier);
                        if (textureModel is null)
                            /// Texture not found (most likely mod removed),
                            /// fall back to default
                            return TextureHelper.GetDefault(textureIdentifier.ForModel, MaybeRelated);

                        return MaybeRelated switch
                        {
                            WorldObject.Object(var @object) => textureModel.Texture.Clip(
                                SourceRects.GetSourceRectangle(
                                    @object,
                                    textureModel.Variation,
                                    textureModel.TextureWidth,
                                    textureModel.TextureHeight
                                )
                            ),
                            WorldObject.TerrainFeature(var terrainFeature) => terrainFeature switch
                            {
                                ResourceClump clump => textureModel.Texture.Clip(new Rectangle(0, 0, 32, 32)),
                                _ => null,
                            },
                            WorldObject.Wallpaper => null,
                            WorldObject.Floor => null,
                            WorldObject.Mailbox => null,
                            WorldObject.Building(var building) => textureModel.Texture.Clip(
                                building.getSourceRect()
                            ),
                            _ => null,
                        };
                    }
                }
        }
    }
}

static class TextureHelper
{
    /// TODO: Do this without `related`?
    public static ClippableSprite? GetDefault(ModelIdentifier modelIdentifier, WorldObject? related)
    {
        return related switch
        {
            WorldObject.Object(var @object) => (modelIdentifier, @object) switch
            {
                ({ Type: TextureType.Craftable }, { bigCraftable.Value: true }) => Game1.bigCraftableSpriteSheet.Clip(
                    StardewValley.Object.getSourceRectForBigCraftable(@object.ParentSheetIndex)
                ),

                ({ Type: TextureType.Craftable }, { bigCraftable.Value: false }) => Game1.objectSpriteSheet.Clip(
                    GameLocation.getSourceRectForObject(@object.ParentSheetIndex)
                ),

                (_, Furniture furniture) when ItemRegistry.GetData(furniture.QualifiedItemId) is { } data =>
                    data.GetTexture().Clip(furniture.sourceRect.Value),

                _ => null,
            },

            WorldObject.TerrainFeature(var terrainFeature) => terrainFeature switch
            {
                ResourceClump resourceclump => Function.Tap<ClippableSprite>(() =>
                {
                    var texture = resourceclump.textureName.Value is { } textureName
                        ? Game1.content.Load<Texture2D>(textureName)
                        : Game1.objectSpriteSheet;

                    var sourceRectForStandardTileSheet = Game1.getSourceRectForStandardTileSheet(
                        texture,
                        resourceclump.parentSheetIndex.Value,
                        16,
                        16
                    );
                    var sourceRect = sourceRectForStandardTileSheet with
                    {
                        Width = resourceclump.width.Value * 16,
                        Height = resourceclump.height.Value * 16,
                    };

                    return texture.Clip(sourceRect);
                }),

                _ => null,
            },

            /// WorldObject.Decoration ???
            _ => null,
        };
    }
}
