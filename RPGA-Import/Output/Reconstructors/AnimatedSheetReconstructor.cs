using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using RPGA_Import.Common;
using RPGA_Import.UniversalModels;
using static RPGA_Import.Common.TileConstants;

namespace RPGA_Import.Output.Reconstructors;

/// <summary>
/// Reconstructs animated tile sheets: 2 rows of 7 animations, vertical alignment.
/// Waterfall tiles are converted to standard terraforming format.
/// Non-animated terraforming tiles are extracted for separate processing.
///
/// This reconstructor works with universal tile types (AnimatedTileType, TerraformingTileType)
/// and has no knowledge of input formats like RPG Maker sheet types.
/// </summary>
public class AnimatedSheetReconstructor
{
    private const int AnimationsPerRow = 7;
    private const int AnimationRows = 2;
    private const int TilesPerAnimation = 2; // Width in tiles
    private const int FramesPerAnimation = 3;
    private const int FrameHeightTiles = 3; // OIXYZA format height

    private readonly ILogger? _logger;

    public AnimatedSheetReconstructor(ILogger? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// Reconstructs an animated tile sheet from universal tiles.
    /// </summary>
    /// <param name="tiles">Universal tiles (AnimatedTileType for animations, TerraformingTileType extracted)</param>
    /// <returns>
    /// - Image: Reconstructed animated sheet image
    /// - ExtractedTerraformingTiles: Non-animated terraforming tiles for separate processing (A2)
    /// </returns>
    public (Image<Rgba32> Image, List<TerraformingTileType> ExtractedTerraformingTiles) Reconstruct(
        List<AbstractTileType> tiles)
    {
        var extractedTerraformingTiles = new List<TerraformingTileType>();
        var animations = new List<Image<Rgba32>>();

        foreach (var tile in tiles)
        {
            if (tile is AnimatedTileType animTile)
            {
                // Check if it's a waterfall animation (frames use Waterfall format)
                if (IsWaterfallAnimation(animTile))
                {
                    var convertedAnimation = ConvertWaterfallToStandardTerraforming(animTile);
                    animations.Add(convertedAnimation);
                }
                else
                {
                    // Standard animation - stack frames vertically
                    var stackedAnimation = StackAnimationFrames(animTile);
                    animations.Add(stackedAnimation);
                }
            }
            else if (tile is TerraformingTileType terraformTile)
            {
                // Extract non-animated terraforming tiles for separate processing
                extractedTerraformingTiles.Add(terraformTile);
            }
        }

        // Create output image: 7 animations wide x 2 animations tall
        // Each animation is 2 tiles wide x 9 tiles tall (3 frames of 2x3 stacked)
        int outputWidth = AnimationsPerRow * TilesPerAnimation * TileSize;  // 672 pixels
        int outputHeight = AnimationRows * FramesPerAnimation * FrameHeightTiles * TileSize; // 864 pixels
        var outputImage = new Image<Rgba32>(outputWidth, outputHeight);

        // Place animations in 7x2 grid
        outputImage.Mutate(ctx =>
        {
            int maxAnimations = AnimationsPerRow * AnimationRows;
            for (int i = 0; i < Math.Min(animations.Count, maxAnimations); i++)
            {
                int row = i / AnimationsPerRow;
                int col = i % AnimationsPerRow;
                int x = col * TilesPerAnimation * TileSize;
                int y = row * FramesPerAnimation * FrameHeightTiles * TileSize;
                ctx.DrawImage(animations[i], new Point(x, y), 1f);
            }
        });

        _logger?.Log($"[Animated Reconstruction] Created {animations.Count} animations, extracted {extractedTerraformingTiles.Count} terraforming tiles");

        return (outputImage, extractedTerraformingTiles);
    }

    private bool IsWaterfallAnimation(AnimatedTileType animTile)
    {
        return animTile.Frames.Count > 0 &&
               animTile.Frames[0] is TerraformingTileType firstFrame &&
               firstFrame.Format == TerraformingFormat.Waterfall;
    }

    /// <summary>
    /// Converts waterfall animation (3 frames of 2x1 LR format) to standard terraforming format (3 frames of 2x3 OIXYZA).
    /// </summary>
    private Image<Rgba32> ConvertWaterfallToStandardTerraforming(AnimatedTileType waterfallAnim)
    {
        int animWidth = TilesPerAnimation * TileSize;  // 96 pixels
        int animHeight = FramesPerAnimation * FrameHeightTiles * TileSize; // 432 pixels (3 frames of 2x3)

        var animation = new Image<Rgba32>(animWidth, animHeight);

        // Process each of the 3 frames
        for (int frameIdx = 0; frameIdx < Math.Min(FramesPerAnimation, waterfallAnim.Frames.Count); frameIdx++)
        {
            if (waterfallAnim.Frames[frameIdx] is not TerraformingTileType waterfallFrame)
                continue;

            // Waterfall frame is 2x1 (LR format)
            var lTile = ImageComposer.CropRegion(waterfallFrame.Image, 0, 0, TileSize, TileSize);
            var rTile = ImageComposer.CropRegion(waterfallFrame.Image, TileSize, 0, TileSize, TileSize);

            // Create the OIXYZA tiles for this frame (2x3 standard format)
            var frameImage = new Image<Rgba32>(animWidth, FrameHeightTiles * TileSize);

            frameImage.Mutate(ctx =>
            {
                // I tile (top-left): Both walls - left wall + water + right wall
                var iTile = CreateSurroundedTile(lTile, rTile);
                ctx.DrawImage(iTile, new Point(0, 0), 1f);

                // O tile (top-right): Pure water - combine water from L and R tiles
                var oTile = CreateWaterTile(lTile, rTile);
                ctx.DrawImage(oTile, new Point(TileSize, 0), 1f);

                // X tile (middle-left): Same as L
                ctx.DrawImage(lTile, new Point(0, TileSize), 1f);

                // Y tile (middle-right): Same as R
                ctx.DrawImage(rTile, new Point(TileSize, TileSize), 1f);

                // Z tile (bottom-left): Same as L
                ctx.DrawImage(lTile.Clone(), new Point(0, 2 * TileSize), 1f);

                // A tile (bottom-right): Same as R
                ctx.DrawImage(rTile.Clone(), new Point(TileSize, 2 * TileSize), 1f);
            });

            // Paste this frame into the animation at the correct vertical position
            int dstY = frameIdx * FrameHeightTiles * TileSize;
            animation.Mutate(ctx => ctx.DrawImage(frameImage, new Point(0, dstY), 1f));
        }

        return animation;
    }

    /// <summary>
    /// Creates O tile - pure water combining water from both L and R tiles.
    /// L tile: 16px wall on left, 32px water on right.
    /// R tile: 32px water on left, 16px wall on right.
    /// </summary>
    private Image<Rgba32> CreateWaterTile(Image<Rgba32> lTile, Image<Rgba32> rTile)
    {
        var waterTile = new Image<Rgba32>(TileSize, TileSize);

        // Extract right 32 pixels from L tile (water portion)
        var lWater = ImageComposer.CropRegion(lTile, HalfTile, 0, TileSize - HalfTile, TileSize);

        // Extract left 16 pixels from R tile (water portion)
        var rWater = ImageComposer.CropRegion(rTile, 0, 0, HalfTile, TileSize);

        // Combine: first 16 pixels from R, next 32 pixels from L
        waterTile.Mutate(ctx =>
        {
            ctx.DrawImage(rWater, new Point(0, 0), 1f);
            ctx.DrawImage(lWater, new Point(HalfTile, 0), 1f);
        });

        return waterTile;
    }

    /// <summary>
    /// Creates I tile - both walls with water in middle.
    /// </summary>
    private Image<Rgba32> CreateSurroundedTile(Image<Rgba32> lTile, Image<Rgba32> rTile)
    {
        var surroundedTile = new Image<Rgba32>(TileSize, TileSize);

        // Left wall from L tile (0 to HalfTile)
        var leftWall = ImageComposer.CropRegion(lTile, 0, 0, HalfTile, TileSize);

        // Middle water from L tile (HalfTile onwards)
        var waterSection = ImageComposer.CropRegion(lTile, HalfTile, 0, TileSize - HalfTile, TileSize);

        // Right wall from R tile (last HalfTile pixels)
        var rightWall = ImageComposer.CropRegion(rTile, TileSize - HalfTile, 0, HalfTile, TileSize);

        surroundedTile.Mutate(ctx =>
        {
            ctx.DrawImage(leftWall, new Point(0, 0), 1f);
            ctx.DrawImage(waterSection, new Point(HalfTile, 0), 1f);
            ctx.DrawImage(rightWall, new Point(TileSize - HalfTile, 0), 1f);
        });

        return surroundedTile;
    }

    /// <summary>
    /// Stacks animation frames vertically.
    /// </summary>
    private Image<Rgba32> StackAnimationFrames(AnimatedTileType animTile)
    {
        if (animTile.Frames.Count == 0)
            throw new ArgumentException("Animation has no frames");

        var frameImages = new List<Image<Rgba32>>();
        foreach (var frame in animTile.Frames)
        {
            frameImages.Add(GetTileImage(frame));
        }

        return ImageComposer.StackVertically(frameImages);
    }

    private Image<Rgba32> GetTileImage(AbstractTileType tile)
    {
        return tile switch
        {
            TerraformingTileType terraformTile => terraformTile.Image.Clone(),
            BasicTileType basicTile => basicTile.Image.Clone(),
            _ => throw new ArgumentException($"Unexpected tile type in animation frame: {tile.GetType().Name}")
        };
    }
}
