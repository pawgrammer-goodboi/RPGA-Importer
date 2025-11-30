using SixLabors.ImageSharp;
using RPGA_Import.UniversalModels;
using SixLabors.ImageSharp.PixelFormats;
using RPGA_Import.Input;
using static RPGA_Import.Common.TileConstants;

namespace RPGA_Import.Input.SheetProcessors;

/// <summary>
/// Processor for A1 tilesheet (Animated water/waterfalls with terraforming)
/// Layout: 16 tiles wide x 12 tiles tall
/// Contains animated water tiles (3 frames: a, b, c) and terraforming tiles (T)
/// </summary>
public class A1SheetProcessor : BaseSheetProcessor
{
    public override TilesetSheetType SheetType => TilesetSheetType.A1;

    public override List<AbstractTileType> ExtractTiles(Image<Rgba32> image, int[] flagsArray)
    {
        var tiles = new List<AbstractTileType>();
        int tileTypeIndex = 0;

        int tilesHigh = image.Height / TileSize;
        int tilesWide = image.Width / TileSize;

        // Process in 3-row sections
        for (int sectionRow = 0; sectionRow < tilesHigh; sectionRow += 3)
        {
            for (int col = 0; col < Math.Min(16, tilesWide); col += 2)
            {
                int colInSection = col % 8;

                // Columns 6-7 in each 8-column section are terraforming (T) or waterfalls (W)
                if (colInSection == 6)
                {
                    // Column 14 is ALWAYS waterfall (for all rows)
                    // First two sections (rows 0-2, 3-5) have terraforming at columns 6-7
                    // Last two sections (rows 6-8, 9-11) have waterfalls at columns 6-7
                    if (col == 14 || sectionRow >= 6)
                    {
                        tiles.Add(ExtractWaterfallAnimation(image, col, sectionRow, flagsArray, tileTypeIndex));
                    }
                    else
                    {
                        tiles.Add(ExtractTerraformingTile(image, col, sectionRow, flagsArray, tileTypeIndex));
                    }
                    tileTypeIndex++;
                }
                else if (colInSection == 0)
                {
                    tiles.Add(ExtractAnimatedTile(image, col, sectionRow, flagsArray, tileTypeIndex));
                    tileTypeIndex++;
                }
            }
        }

        return tiles;
    }

    /// <summary>
    /// Extract a terraforming tile (2x3)
    /// </summary>
    private TerraformingTileType ExtractTerraformingTile(
        Image<Rgba32> image,
        int col,
        int sectionRow,
        int[] flagsArray,
        int tileIndex)
    {
        var terraformImage = ExtractImageRegion(
            image,
            col * TileSize,
            sectionRow * TileSize,
            2 * TileSize,
            3 * TileSize
        );

        var flags = GetFlags(flagsArray, tileIndex);

        return new TerraformingTileType(
            terraformImage,
            TerraformingFormat.Standard,
            flags
        );
    }

    /// <summary>
    /// Extract an animated water tile (3 frames: a, b, c)
    /// Each frame is 2x3 tiles
    /// </summary>
    private AnimatedTileType ExtractAnimatedTile(
        Image<Rgba32> image,
        int col,
        int sectionRow,
        int[] flagsArray,
        int tileIndex)
    {
        // Extract 3 frames
        // Frame a: columns 0-1
        // Frame b: columns 2-3
        // Frame c: columns 4-5
        var frameA = ExtractImageRegion(
            image,
            (col + 0) * TileSize,
            sectionRow * TileSize,
            2 * TileSize,
            3 * TileSize
        );

        var frameB = ExtractImageRegion(
            image,
            (col + 2) * TileSize,
            sectionRow * TileSize,
            2 * TileSize,
            3 * TileSize
        );

        var frameC = ExtractImageRegion(
            image,
            (col + 4) * TileSize,
            sectionRow * TileSize,
            2 * TileSize,
            3 * TileSize
        );

        var flags = GetFlags(flagsArray, tileIndex);

        // Create terraforming tile types for each frame
        var frames = new List<AbstractTileType>
        {
            new TerraformingTileType(frameA, TerraformingFormat.Standard, flags),
            new TerraformingTileType(frameB, TerraformingFormat.Standard, flags),
            new TerraformingTileType(frameC, TerraformingFormat.Standard, flags)
        };

        return new AnimatedTileType(
            frames,
            AnimationType.Terraforming,
            flags
        );
    }

    /// <summary>
    /// Extract a waterfall animation (3 frames vertically)
    /// Each frame is 2x1 tiles (Left and Right)
    /// Waterfalls use the Waterfall terraforming format
    /// </summary>
    private AnimatedTileType ExtractWaterfallAnimation(
        Image<Rgba32> image,
        int col,
        int startRow,
        int[] flagsArray,
        int tileIndex)
    {
        var flags = GetFlags(flagsArray, tileIndex);
        var frames = new List<AbstractTileType>();

        // Extract 3 frames (vertically stacked)
        for (int frame = 0; frame < 3; frame++)
        {
            var waterfallImage = ExtractImageRegion(
                image,
                col * TileSize,
                (startRow + frame) * TileSize,
                2 * TileSize,
                TileSize
            );

            frames.Add(new TerraformingTileType(
                waterfallImage,
                TerraformingFormat.Waterfall,
                flags
            ));
        }

        return new AnimatedTileType(
            frames,
            AnimationType.Terraforming,
            flags
        );
    }
}
