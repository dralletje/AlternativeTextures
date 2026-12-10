using System;
using System.Collections.Generic;
using System.Linq;
using AlternativeTextures.App.UI;
using Incubator;
using Incubator.MonoGame;
using Dral.Sprites;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.GameData.FloorsAndPaths;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using AlternativeTextures.Drawing;

namespace AlternativeTextures.Framework.Paintable;

static class DrawPaintable
{
    public static ClippableSprite? PreviewTextureForFloor(UniqueTextureIdentifier textureIdentifier, WorldObject? maybeRelated)
    {
        var fullTexture = maybeRelated switch
        {
            WorldObject.TerrainFeature(Flooring flooring)
                when textureIdentifier.IsDefault && Flooring.TryGetData(flooring.whichFloor.Value, out var data) =>
                Game1.content.Load<Texture2D>(data.Texture).Clip(new Rectangle(data.Corner.X, data.Corner.Y, 64, 64)),
            _ => AlternativeTextures.textureManager.GetTexture(textureIdentifier)?.Texture is { } texture
                ? new TextureSprite(texture)
                : null,
        };

        if (fullTexture is null)
            return null;

        var sourceRectPosition = maybeRelated switch
        {
            WorldObject.TerrainFeature(Flooring flooring) => Flooring.drawGuide[SourceRects.FlooringDrawSum(flooring)],
            _ => 0,
        };

        return fullTexture.Clip(new Rectangle(sourceRectPosition % 16 * 16, sourceRectPosition / 16 * 16, 16, 16));
    }

    public static ISprite? PreviewTexture(UniqueTextureIdentifier textureIdentifier, WorldObject? MaybeRelated)
    {
        switch (textureIdentifier)
        {
            case { ForModel.Type: TextureType.Tree }:
                {
                    var textureModel = AlternativeTextures.textureManager.GetTexture(textureIdentifier);
                    var drawable_tree = new DrawableWorldObject.Tree(textureIdentifier.ForModel) with { HasMoss = true };
                    if (MaybeRelated is WorldObject.TerrainFeature { terrainFeature: StardewValley.TerrainFeatures.Tree tree })
                        return drawable_tree.With(tree).Sprite(textureModel, location: tree.Location);
                    else
                        return drawable_tree.Sprite(textureModel, location: null);
                }
            case { ForModel.Type: TextureType.Flooring }:
                return PreviewTextureForFloor(textureIdentifier, MaybeRelated);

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
                                Tree tree => new ClippableSprite([
                                    new ClippableSprite([
                                        textureModel.Texture.Clip(Tree.shadowSourceRect),
                                        textureModel.Texture.Clip(Tree.stumpSourceRect),
                                    ]).Translate(new(Tree.treeTopSourceRect.Width - 32, Tree.treeTopSourceRect.Height - 32)),
                                    textureModel.Texture.Clip(Tree.treeTopSourceRect),
                                ]),

                                FruitTree fruitTree => textureModel.Texture.Clip(
                                    SourceRects.GetFruitTreeSourceRect(
                                        fruitTree,
                                        textureModel.Variation,
                                        textureModel.TextureHeight
                                    )
                                ),
                                Flooring flooring => textureModel.Texture.Clip(
                                    SourceRects.GetFlooringSourceRect(
                                        flooring,
                                        textureModel.Variation,
                                        textureModel.TextureHeight
                                    )
                                ),
                                HoeDirt hoeDirt => textureModel.Texture.Clip(
                                    SourceRects.GetCropSourceRect(
                                        hoeDirt.crop,
                                        textureModel.Variation,
                                        textureModel.TextureHeight
                                    )
                                ),
                                Grass grass => textureModel.Texture.Clip(
                                    SourceRects.GetGrassSourceRect(
                                        grass,
                                        textureModel.Variation,
                                        textureModel.TextureHeight
                                    )
                                ),
                                Bush bush => textureModel.Texture.Clip(
                                    SourceRects.GetBushSourceRect(bush, textureModel.Variation, textureModel.TextureHeight)
                                ),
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
        var variation = -1;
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
                Tree tree => new ClippableSprite([
                    new ClippableSprite([
                        tree.texture.Value.Clip(Tree.shadowSourceRect),
                        tree.texture.Value.Clip(Tree.stumpSourceRect),
                    ]).Translate(new(Tree.treeTopSourceRect.Width - 32, Tree.treeTopSourceRect.Height - 32)),
                    tree.texture.Value.Clip(Tree.treeTopSourceRect),
                ]),

                FruitTree fruitTree => fruitTree.texture.Clip(
                    SourceRects.GetFruitTreeSourceRect(fruitTree, variation, 0)
                ),

                Flooring flooring => Function.Tap<ClippableSprite>(() =>
                {
                    var whichFloor = flooring.whichFloor.Value.ToString();
                    var floorData = Game1.content.Load<Dictionary<string, FloorPathData>>("Data/FloorsAndPaths");
                    var texturePath =
                        Game1.GetSeasonForLocation(flooring.Location) is Season.Winter
                        && (flooring.Location == null || !flooring.Location.isGreenhouse.Value)
                            ? floorData[whichFloor].WinterTexture
                            : floorData[whichFloor].Texture;
                    Console.Log($"Default path texture: {texturePath}");
                    var texture = Game1.content.Load<Texture2D>(texturePath);
                    return texture.Clip(SourceRects.GetFlooringSourceRect(flooring, variation, 0));
                }),

                HoeDirt hoeDirt => Game1.cropSpriteSheet.Clip(
                    SourceRects.GetCropSourceRect(hoeDirt.crop, variation, 0)
                ),

                Grass grass => grass.texture.Value.Clip(SourceRects.GetGrassSourceRect(grass, variation, 0)),

                Bush bush => Bush.texture.Value.Clip(SourceRects.GetBushSourceRect(bush, variation, 0)),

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
