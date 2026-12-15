using System;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using Object = StardewValley.Object;

namespace AlternativeTextures.Framework;

static class SourceRects
{
    internal static Rectangle GetSourceRectangle(Object target, int variation, int textureWidth, int textureHeight)
    {
        var textureOffset = 0;
        var sourceRect = new Rectangle(0, textureOffset, textureWidth, textureHeight);
        if (target is Fence fence)
        {
            sourceRect = SourceRects.GetFenceSourceRect(fence, variation, textureHeight);
        }
        else if (target is Furniture furniture)
        {
            sourceRect = furniture.sourceRect.Value;
            sourceRect.X -= furniture.defaultSourceRect.X;
            sourceRect.Y = textureOffset;
        }

        if (sourceRect.Width > 32)
        {
            sourceRect.Width = 32;
        }
        return sourceRect;
    }

    public static Rectangle GetFenceSourceRect(Fence fence, int variation, int textureHeight)
    {
        var sourceRectPosition = 1;
        var textureOffset = variation == -1 ? 0 : 0;
        if (fence.health.Value > 1f || fence.repairQueued.Value)
        {
            var drawSum = fence.getDrawSum();
            sourceRectPosition = Fence.fenceDrawGuide[drawSum];

            var gateOffset = fence.isGate.Value && variation != -1 ? 128 : 0;
            if (fence.isGate.Value)
            {
                Vector2 offset = new Vector2(0f, 0f);
                switch (drawSum)
                {
                    case 10:
                        return new Rectangle(
                            (fence.gatePosition.Value == 88) ? 24 : 0,
                            textureOffset + (192 - gateOffset) + 16,
                            24,
                            32
                        );
                    case 100:
                        return new Rectangle(
                            (fence.gatePosition.Value == 88) ? 24 : 0,
                            textureOffset + (240 - gateOffset) + 16,
                            24,
                            32
                        );
                    case 1000:
                        return new Rectangle(
                            (fence.gatePosition.Value == 88) ? 24 : 0,
                            textureOffset + (288 - gateOffset),
                            24,
                            32
                        );
                    case 500:
                        return new Rectangle(
                            (fence.gatePosition.Value == 88) ? 24 : 0,
                            textureOffset + (320 - gateOffset),
                            24,
                            32
                        );
                    case 110:
                        return new Rectangle(
                            (fence.gatePosition.Value == 88) ? 24 : 0,
                            textureOffset + (128 - gateOffset),
                            24,
                            32
                        );
                    case 1500:
                        return new Rectangle(
                            (fence.gatePosition.Value == 88) ? 16 : 0,
                            textureOffset + (160 - gateOffset),
                            16,
                            16
                        );
                }
                sourceRectPosition = 5;
            }
        }

        return new Rectangle(
            sourceRectPosition * Fence.fencePieceWidth % fence.fenceTexture.Value.Bounds.Width,
            textureOffset
                + (
                    sourceRectPosition
                    * Fence.fencePieceWidth
                    / fence.fenceTexture.Value.Bounds.Width
                    * Fence.fencePieceHeight
                ),
            Fence.fencePieceWidth,
            Fence.fencePieceHeight
        );
    }
}
