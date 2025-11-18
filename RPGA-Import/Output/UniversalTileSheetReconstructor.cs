using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using RPGA_Import.Input;
using RPGA_Import.UniversalModels;

namespace RPGA_Import.Output;

/// <summary>
/// Reconstructs tilesheet images from extracted universal tile types
/// </summary>
public class UniversalTileSheetReconstructor
{
    private const int TILE_SIZE = 48;
    private const int HALF_TILE = TILE_SIZE / 2;

    /// <summary>
    /// Reconstruct tilesheet based on sheet type
    /// </summary>
    public Image<Rgba32> ReconstructSheet(
        List<AbstractTileType> tiles,
        TilesetSheetType sheetType,
        out List<TerraformingTileType>? extractedA1TerraformingTiles,
        List<TerraformingTileType>? a1TerraformingTilesInput = null)
    {
        extractedA1TerraformingTiles = null;

        return sheetType switch
        {
            TilesetSheetType.A1 => ReconstructA1(tiles, out extractedA1TerraformingTiles),
            TilesetSheetType.A2 => ReconstructA2(tiles, a1TerraformingTilesInput),
            TilesetSheetType.A3 => ReconstructA3(tiles),
            TilesetSheetType.A4 => ReconstructA4(tiles),
            TilesetSheetType.A5 => ReconstructBasicTiles(tiles, tilesPerRow: 8),
            TilesetSheetType.B => ReconstructBasicTiles(tiles, tilesPerRow: 16),
            TilesetSheetType.C => ReconstructBasicTiles(tiles, tilesPerRow: 16),
            TilesetSheetType.D => ReconstructBasicTiles(tiles, tilesPerRow: 16),
            TilesetSheetType.E => ReconstructBasicTiles(tiles, tilesPerRow: 16),
            _ => ReconstructBasicTiles(tiles, tilesPerRow: 16)
        };
    }

    /// <summary>
    /// Reconstruct A1 sheet: 2 rows of 7 animations, vertical alignment
    /// Waterfall tiles are converted to standard terraforming format
    /// Terraforming tiles are extracted for A2 sheet
    /// </summary>
    private Image<Rgba32> ReconstructA1(
        List<AbstractTileType> tiles,
        out List<TerraformingTileType> extractedTerraformingTiles)
    {
        extractedTerraformingTiles = new List<TerraformingTileType>();
        var animations = new List<Image<Rgba32>>();

        foreach (var tile in tiles)
        {
            if (tile is AnimatedTileType animTile)
            {
                // Check if it's a waterfall animation (frames use Waterfall format)
                if (animTile.Frames.Count > 0 &&
                    animTile.Frames[0] is TerraformingTileType firstFrame &&
                    firstFrame.Format == TerraformingFormat.Waterfall)
                {
                    // Convert waterfall animation to standard terraforming format
                    var convertedAnimation = ConvertWaterfallAnimationToStandardTerraforming(animTile);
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
                // Extract terraforming tiles for A2 sheet
                extractedTerraformingTiles.Add(terraformTile);
            }
        }

        // Create output image: 7 animations wide x 2 animations tall
        // Each animation is 2 tiles wide x 9 tiles tall (3 frames of 2x3 stacked)
        int outputWidth = 7 * 2 * TILE_SIZE;  // 672 pixels
        int outputHeight = 2 * 9 * TILE_SIZE; // 864 pixels
        var outputImage = new Image<Rgba32>(outputWidth, outputHeight);

        // Place animations in 7x2 grid
        outputImage.Mutate(ctx =>
        {
            for (int i = 0; i < Math.Min(animations.Count, 14); i++)
            {
                int row = i / 7;
                int col = i % 7;
                int x = col * 2 * TILE_SIZE;
                int y = row * 9 * TILE_SIZE;
                ctx.DrawImage(animations[i], new Point(x, y), 1f);
            }
        });

        Console.WriteLine($"[A1 Reconstruction] Created {animations.Count} animations, extracted {extractedTerraformingTiles.Count} terraforming tiles");

        return outputImage;
    }

    /// <summary>
    /// Convert waterfall animation (3 frames of 2x1 LR format) to standard terraforming format (3 frames of 2x3 IOXYZA)
    /// Based on A1SpritesheetConverter.ExtractWaterfallAnimation
    /// </summary>
    private Image<Rgba32> ConvertWaterfallAnimationToStandardTerraforming(AnimatedTileType waterfallAnim)
    {
        int animWidth = 2 * TILE_SIZE;  // 96 pixels
        int animHeight = 3 * 3 * TILE_SIZE; // 432 pixels (3 frames of 2x3)

        var animation = new Image<Rgba32>(animWidth, animHeight);

        // Process each of the 3 frames
        for (int frameIdx = 0; frameIdx < Math.Min(3, waterfallAnim.Frames.Count); frameIdx++)
        {
            if (waterfallAnim.Frames[frameIdx] is not TerraformingTileType waterfallFrame)
                continue;

            // Waterfall frame is 2x1 (LR format)
            var lTile = waterfallFrame.Image.Clone(ctx => ctx.Crop(new Rectangle(0, 0, TILE_SIZE, TILE_SIZE)));
            var rTile = waterfallFrame.Image.Clone(ctx => ctx.Crop(new Rectangle(TILE_SIZE, 0, TILE_SIZE, TILE_SIZE)));

            // Create the IOXYZA tiles for this frame (2x3 standard format)
            var frameImage = new Image<Rgba32>(animWidth, 3 * TILE_SIZE);

            // I tile (top-left): Both walls - left wall + water + right wall
            var iTile = CreateSurroundedTile(lTile, rTile);
            frameImage.Mutate(ctx => ctx.DrawImage(iTile, new Point(0, 0), 1f));

            // O tile (top-right): Pure water - combine water from L and R tiles
            var oTile = CreateWaterTile(lTile, rTile);
            frameImage.Mutate(ctx => ctx.DrawImage(oTile, new Point(TILE_SIZE, 0), 1f));

            // X tile (middle-left): Same as L
            frameImage.Mutate(ctx => ctx.DrawImage(lTile, new Point(0, TILE_SIZE), 1f));

            // Y tile (middle-right): Same as R
            frameImage.Mutate(ctx => ctx.DrawImage(rTile, new Point(TILE_SIZE, TILE_SIZE), 1f));

            // Z tile (bottom-left): Same as L
            frameImage.Mutate(ctx => ctx.DrawImage(lTile.Clone(), new Point(0, 2 * TILE_SIZE), 1f));

            // A tile (bottom-right): Same as R
            frameImage.Mutate(ctx => ctx.DrawImage(rTile.Clone(), new Point(TILE_SIZE, 2 * TILE_SIZE), 1f));

            // Paste this frame into the animation at the correct vertical position
            int dstY = frameIdx * 3 * TILE_SIZE;
            animation.Mutate(ctx => ctx.DrawImage(frameImage, new Point(0, dstY), 1f));
        }

        return animation;
    }

    /// <summary>
    /// Create O tile - pure water combining water from both L and R tiles
    /// L tile: 16px wall on left, 32px water on right
    /// R tile: 32px water on left, 16px wall on right
    /// </summary>
    private Image<Rgba32> CreateWaterTile(Image<Rgba32> lTile, Image<Rgba32> rTile)
    {
        var waterTile = new Image<Rgba32>(TILE_SIZE, TILE_SIZE);

        // Extract right 32 pixels from L tile (water portion)
        var lWater = lTile.Clone(ctx => ctx.Crop(new Rectangle(HALF_TILE, 0, TILE_SIZE - HALF_TILE, TILE_SIZE)));

        // Extract left 16 pixels from R tile (water portion)
        var rWater = rTile.Clone(ctx => ctx.Crop(new Rectangle(0, 0, HALF_TILE, TILE_SIZE)));

        // Combine: first 16 pixels from R, next 32 pixels from L
        waterTile.Mutate(ctx =>
        {
            ctx.DrawImage(rWater, new Point(0, 0), 1f);
            ctx.DrawImage(lWater, new Point(HALF_TILE, 0), 1f);
        });

        return waterTile;
    }

    /// <summary>
    /// Create I tile - both walls with water in middle
    /// </summary>
    private Image<Rgba32> CreateSurroundedTile(Image<Rgba32> lTile, Image<Rgba32> rTile)
    {
        var surroundedTile = new Image<Rgba32>(TILE_SIZE, TILE_SIZE);

        // Left wall from L tile (0 to HALF_TILE)
        var leftWall = lTile.Clone(ctx => ctx.Crop(new Rectangle(0, 0, HALF_TILE, TILE_SIZE)));

        // Middle water from L tile (HALF_TILE onwards)
        var waterSection = lTile.Clone(ctx => ctx.Crop(new Rectangle(HALF_TILE, 0, TILE_SIZE - HALF_TILE, TILE_SIZE)));

        // Right wall from R tile (last HALF_TILE pixels)
        var rightWall = rTile.Clone(ctx => ctx.Crop(new Rectangle(TILE_SIZE - HALF_TILE, 0, HALF_TILE, TILE_SIZE)));

        surroundedTile.Mutate(ctx =>
        {
            ctx.DrawImage(leftWall, new Point(0, 0), 1f);
            ctx.DrawImage(waterSection, new Point(HALF_TILE, 0), 1f);
            ctx.DrawImage(rightWall, new Point(TILE_SIZE - HALF_TILE, 0), 1f);
        });

        return surroundedTile;
    }

    /// <summary>
    /// Stack animation frames vertically
    /// </summary>
    private Image<Rgba32> StackAnimationFrames(AnimatedTileType animTile)
    {
        if (animTile.Frames.Count == 0)
            throw new ArgumentException("Animation has no frames");

        // Get dimensions from first frame
        var firstFrameImage = GetTileImage(animTile.Frames[0]);
        int frameWidth = firstFrameImage.Width;
        int frameHeight = firstFrameImage.Height;

        int animWidth = frameWidth;
        int animHeight = frameHeight * animTile.Frames.Count;

        var animation = new Image<Rgba32>(animWidth, animHeight);

        // Stack frames vertically
        animation.Mutate(ctx =>
        {
            for (int i = 0; i < animTile.Frames.Count; i++)
            {
                var frameImage = GetTileImage(animTile.Frames[i]);
                int y = i * frameHeight;
                ctx.DrawImage(frameImage, new Point(0, y), 1f);
            }
        });

        return animation;
    }

    /// <summary>
    /// Reconstruct A2 sheet: place all tiles including A1 terraforming tiles
    /// Layout: 8 tiles per row (each tile is 2x3)
    /// </summary>
    private Image<Rgba32> ReconstructA2(
        List<AbstractTileType> tiles,
        List<TerraformingTileType>? a1TerraformingTiles)
    {
        var allTiles = new List<AbstractTileType>();

        // Add A2 tiles first
        allTiles.AddRange(tiles);

        // Add A1 terraforming tiles at the end (if any)
        if (a1TerraformingTiles != null)
            allTiles.AddRange(a1TerraformingTiles);

        // Layout: 8 tile types per row, each tile is 2x3 tiles
        const int tilesPerRow = 8;
        int numRows = (allTiles.Count + tilesPerRow - 1) / tilesPerRow;

        int outputWidth = tilesPerRow * 2 * TILE_SIZE;  // 8 tiles * 2 tiles wide = 768 pixels
        int outputHeight = numRows * 3 * TILE_SIZE;      // N rows * 3 tiles tall

        var outputImage = new Image<Rgba32>(outputWidth, outputHeight);

        outputImage.Mutate(ctx =>
        {
            for (int i = 0; i < allTiles.Count; i++)
            {
                int row = i / tilesPerRow;
                int col = i % tilesPerRow;
                int x = col * 2 * TILE_SIZE;
                int y = row * 3 * TILE_SIZE;

                var tileImage = GetTileImage(allTiles[i]);
                ctx.DrawImage(tileImage, new Point(x, y), 1f);
            }
        });

        Console.WriteLine($"[A2 Reconstruction] Placed {allTiles.Count} tiles ({a1TerraformingTiles?.Count ?? 0} from A1)");

        return outputImage;
    }

    /// <summary>
    /// Reconstruct A3 sheet: convert roof format to standard terraforming, keep walls as is
    /// Each structural tile is placed in a row of 8 tile types
    /// </summary>
    private Image<Rgba32> ReconstructA3(List<AbstractTileType> tiles)
    {
        var convertedTiles = new List<Image<Rgba32>>();

        foreach (var tile in tiles)
        {
            if (tile is StructuralTileType structTile)
            {
                // A3 tiles need roof conversion from RR format to OIXYZA format
                // Then combine with wall to get 2x5 output
                var convertedImage = ConvertA3StructuralTile(structTile);
                convertedTiles.Add(convertedImage);
            }
            else
            {
                convertedTiles.Add(GetTileImage(tile));
            }
        }

        // Layout: 8 tile types per row, each tile is 2x5 tiles for A3
        const int tilesPerRow = 8;
        int numRows = (convertedTiles.Count + tilesPerRow - 1) / tilesPerRow;

        int outputWidth = tilesPerRow * 2 * TILE_SIZE;  // 8 tiles * 2 tiles wide
        int outputHeight = numRows * 5 * TILE_SIZE;      // N rows * 5 tiles tall

        var outputImage = new Image<Rgba32>(outputWidth, outputHeight);

        outputImage.Mutate(ctx =>
        {
            for (int i = 0; i < convertedTiles.Count; i++)
            {
                int row = i / tilesPerRow;
                int col = i % tilesPerRow;
                int x = col * 2 * TILE_SIZE;
                int y = row * 5 * TILE_SIZE;

                ctx.DrawImage(convertedTiles[i], new Point(x, y), 1f);
            }
        });

        Console.WriteLine($"[A3 Reconstruction] Converted and placed {convertedTiles.Count} structural tiles");

        return outputImage;
    }

    /// <summary>
    /// Convert A3 structural tile from RR format to OIXYZA format, then combine with wall
    /// Based on tileset_converter.py
    /// Input: Roof is 2x2 (RR format), Wall is 2x2
    /// Output: 2x5 (2x3 OIXYZA + 2x2 wall)
    /// </summary>
    private Image<Rgba32> ConvertA3StructuralTile(StructuralTileType structTile)
    {
        var roofImage = structTile.Roof.Image;
        var wallImage = structTile.Wall.Image;

        // Extract the 4 R tiles (roof) from 2x2 roof image
        var rTiles = new Image<Rgba32>[4];
        for (int row = 0; row < 2; row++)
        {
            for (int col = 0; col < 2; col++)
            {
                int idx = row * 2 + col;
                rTiles[idx] = roofImage.Clone(ctx => ctx.Crop(new Rectangle(
                    col * TILE_SIZE,
                    row * TILE_SIZE,
                    TILE_SIZE,
                    TILE_SIZE)));
            }
        }

        // Create converted roof in OIXYZA format (2x3 tiles)
        var convertedRoof = new Image<Rgba32>(2 * TILE_SIZE, 3 * TILE_SIZE);

        convertedRoof.Mutate(ctx =>
        {
            // Row 0: O and I tiles
            var oTile = CreateOuterTile(rTiles);
            var iTile = CreateInnerTile(rTiles);
            ctx.DrawImage(oTile, new Point(0, 0), 1f);
            ctx.DrawImage(iTile, new Point(TILE_SIZE, 0), 1f);

            // Row 1: X and Y tiles (rTiles[0] and rTiles[1])
            ctx.DrawImage(rTiles[0], new Point(0, TILE_SIZE), 1f);
            ctx.DrawImage(rTiles[1], new Point(TILE_SIZE, TILE_SIZE), 1f);

            // Row 2: Z and A tiles (rTiles[2] and rTiles[3])
            ctx.DrawImage(rTiles[2], new Point(0, 2 * TILE_SIZE), 1f);
            ctx.DrawImage(rTiles[3], new Point(TILE_SIZE, 2 * TILE_SIZE), 1f);
        });

        // Combine converted roof (2x3) with wall (2x2) to get 2x5
        var outputImage = new Image<Rgba32>(2 * TILE_SIZE, 5 * TILE_SIZE);

        outputImage.Mutate(ctx =>
        {
            ctx.DrawImage(convertedRoof, new Point(0, 0), 1f);
            ctx.DrawImage(wallImage, new Point(0, 3 * TILE_SIZE), 1f);
        });

        return outputImage;
    }

    /// <summary>
    /// Create O tile from outer quarters of the 4 R tiles
    /// Based on tileset_converter.py
    /// </summary>
    private Image<Rgba32> CreateOuterTile(Image<Rgba32>[] rTiles)
    {
        var oTile = new Image<Rgba32>(TILE_SIZE, TILE_SIZE);

        oTile.Mutate(ctx =>
        {
            // Top-left quarter from rTiles[0]
            var tlQuarter = rTiles[0].Clone(c => c.Crop(new Rectangle(0, 0, HALF_TILE, HALF_TILE)));
            ctx.DrawImage(tlQuarter, new Point(0, 0), 1f);

            // Top-right quarter from rTiles[1]
            var trQuarter = rTiles[1].Clone(c => c.Crop(new Rectangle(HALF_TILE, 0, HALF_TILE, HALF_TILE)));
            ctx.DrawImage(trQuarter, new Point(HALF_TILE, 0), 1f);

            // Bottom-left quarter from rTiles[2]
            var blQuarter = rTiles[2].Clone(c => c.Crop(new Rectangle(0, HALF_TILE, HALF_TILE, HALF_TILE)));
            ctx.DrawImage(blQuarter, new Point(0, HALF_TILE), 1f);

            // Bottom-right quarter from rTiles[3]
            var brQuarter = rTiles[3].Clone(c => c.Crop(new Rectangle(HALF_TILE, HALF_TILE, HALF_TILE, HALF_TILE)));
            ctx.DrawImage(brQuarter, new Point(HALF_TILE, HALF_TILE), 1f);
        });

        return oTile;
    }

    /// <summary>
    /// Create I tile from inner corners of the 4 R tiles, switched diagonally
    /// Based on tileset_converter.py
    /// </summary>
    private Image<Rgba32> CreateInnerTile(Image<Rgba32>[] rTiles)
    {
        var iTile = new Image<Rgba32>(TILE_SIZE, TILE_SIZE);

        iTile.Mutate(ctx =>
        {
            // Top-left quarter: bottom-right inner corner from rTiles[0]
            var tlQuarter = rTiles[0].Clone(c => c.Crop(new Rectangle(HALF_TILE, HALF_TILE, HALF_TILE, HALF_TILE)));
            ctx.DrawImage(tlQuarter, new Point(0, 0), 1f);

            // Top-right quarter: bottom-left inner corner from rTiles[1]
            var trQuarter = rTiles[1].Clone(c => c.Crop(new Rectangle(0, HALF_TILE, HALF_TILE, HALF_TILE)));
            ctx.DrawImage(trQuarter, new Point(HALF_TILE, 0), 1f);

            // Bottom-left quarter: top-right inner corner from rTiles[2]
            var blQuarter = rTiles[2].Clone(c => c.Crop(new Rectangle(HALF_TILE, 0, HALF_TILE, HALF_TILE)));
            ctx.DrawImage(blQuarter, new Point(0, HALF_TILE), 1f);

            // Bottom-right quarter: top-left inner corner from rTiles[3]
            var brQuarter = rTiles[3].Clone(c => c.Crop(new Rectangle(0, 0, HALF_TILE, HALF_TILE)));
            ctx.DrawImage(brQuarter, new Point(HALF_TILE, HALF_TILE), 1f);
        });

        return iTile;
    }

    /// <summary>
    /// Reconstruct A4 sheet: 8 tile types per row
    /// Each tile is 2x5 (2x3 terraforming + 2x2 wall)
    /// </summary>
    private Image<Rgba32> ReconstructA4(List<AbstractTileType> tiles)
    {
        const int tilesPerRow = 8;
        int numRows = (tiles.Count + tilesPerRow - 1) / tilesPerRow;

        int outputWidth = tilesPerRow * 2 * TILE_SIZE;  // 8 tiles * 2 tiles wide
        int outputHeight = numRows * 5 * TILE_SIZE;      // N rows * 5 tiles tall

        var outputImage = new Image<Rgba32>(outputWidth, outputHeight);

        outputImage.Mutate(ctx =>
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                int row = i / tilesPerRow;
                int col = i % tilesPerRow;
                int x = col * 2 * TILE_SIZE;
                int y = row * 5 * TILE_SIZE;

                // A4 tiles are StructuralTileTypeV2 with Roof (2x3) + Wall (2x2)
                // Combine them vertically into 2x5
                var tileImage = GetStructuralTileImage(tiles[i]);
                ctx.DrawImage(tileImage, new Point(x, y), 1f);
            }
        });

        Console.WriteLine($"[A4 Reconstruction] Placed {tiles.Count} tiles");

        return outputImage;
    }

    /// <summary>
    /// Get the combined image for a structural tile (roof + wall)
    /// </summary>
    private Image<Rgba32> GetStructuralTileImage(AbstractTileType tile)
    {
        if (tile is not StructuralTileType structTile)
            return GetTileImage(tile);

        // Combine roof and wall vertically
        int roofHeight = structTile.Roof.Image.Height;
        int wallHeight = structTile.Wall.Image.Height;
        int width = structTile.Roof.Image.Width;

        var combinedImage = new Image<Rgba32>(width, roofHeight + wallHeight);

        combinedImage.Mutate(ctx =>
        {
            ctx.DrawImage(structTile.Roof.Image, new Point(0, 0), 1f);
            ctx.DrawImage(structTile.Wall.Image, new Point(0, roofHeight), 1f);
        });

        return combinedImage;
    }

    /// <summary>
    /// Reconstruct basic tiles: arranged in rows
    /// </summary>
    private Image<Rgba32> ReconstructBasicTiles(List<AbstractTileType> tiles, int tilesPerRow)
    {
        if (tiles.Count == 0)
            return new Image<Rgba32>(TILE_SIZE, TILE_SIZE);

        int numRows = (tiles.Count + tilesPerRow - 1) / tilesPerRow;

        int outputWidth = tilesPerRow * TILE_SIZE;
        int outputHeight = numRows * TILE_SIZE;

        var outputImage = new Image<Rgba32>(outputWidth, outputHeight);

        outputImage.Mutate(ctx =>
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                int row = i / tilesPerRow;
                int col = i % tilesPerRow;
                int x = col * TILE_SIZE;
                int y = row * TILE_SIZE;

                var tileImage = GetTileImage(tiles[i]);
                ctx.DrawImage(tileImage, new Point(x, y), 1f);
            }
        });

        Console.WriteLine($"[Basic Tiles Reconstruction] Placed {tiles.Count} tiles");

        return outputImage;
    }

    /// <summary>
    /// Get the image from an abstract tile type
    /// </summary>
    private Image<Rgba32> GetTileImage(AbstractTileType tile)
    {
        return tile switch
        {
            TerraformingTileType terraformTile => terraformTile.Image.Clone(),
            StructuralTileType structTile => (structTile.Roof?.Image ?? structTile.Wall.Image).Clone(),
            BasicTileType basicTile => basicTile.Image.Clone(),
            AnimatedTileType animTile => StackAnimationFrames(animTile),
            _ => throw new ArgumentException($"Unknown tile type: {tile.GetType().Name}")
        };
    }
}
