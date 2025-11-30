using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using RPGA_Import.Common;
using RPGA_Import.UniversalModels;
using static RPGA_Import.Common.TileConstants;

namespace RPGA_Import.Output.Reconstructors;

/// <summary>
/// Reconstructs structural tile sheets.
/// Each structural tile consists of a roof (terraforming) + wall component.
/// Output format is 2x5 tiles (2x3 OIXYZA roof + 2x2 wall).
///
/// This reconstructor works with universal tile types - it checks the roof's
/// TerraformingFormat to determine if conversion is needed (RpgMakerRoof format
/// requires RR→OIXYZA conversion, Standard format is used as-is).
/// </summary>
public class StructuralSheetReconstructor
{
    private const int TilesPerRow = 8;
    private const int TileWidthInUnits = 2;
    private const int OutputTileHeightInUnits = 5; // 2x3 roof + 2x2 wall

    private readonly ILogger? _logger;

    public StructuralSheetReconstructor(ILogger? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// Reconstructs a structural tile sheet from universal tiles.
    /// </summary>
    /// <param name="tiles">Structural tiles to reconstruct</param>
    /// <returns>Reconstructed image</returns>
    public Image<Rgba32> Reconstruct(List<AbstractTileType> tiles)
    {
        var convertedTiles = new List<Image<Rgba32>>();
        int convertedCount = 0;
        int directCount = 0;

        foreach (var tile in tiles)
        {
            if (tile is StructuralTileType structTile)
            {
                // Check roof format to determine conversion needed
                if (structTile.Roof.Format == TerraformingFormat.RpgMakerRoof)
                {
                    // RR format (2x2) needs conversion to OIXYZA (2x3)
                    var convertedImage = ConvertRRToOIXYZA(structTile);
                    convertedTiles.Add(convertedImage);
                    convertedCount++;
                }
                else
                {
                    // Already in Standard/OIXYZA format - combine directly
                    var combinedImage = CombineRoofAndWall(structTile);
                    convertedTiles.Add(combinedImage);
                    directCount++;
                }
            }
            else
            {
                convertedTiles.Add(GetTileImage(tile));
            }
        }

        // Layout: 8 tile types per row, each tile is 2x5 tiles
        int numRows = (convertedTiles.Count + TilesPerRow - 1) / TilesPerRow;

        int outputWidth = TilesPerRow * TileWidthInUnits * TileSize;
        int outputHeight = numRows * OutputTileHeightInUnits * TileSize;

        var outputImage = new Image<Rgba32>(outputWidth, outputHeight);

        outputImage.Mutate(ctx =>
        {
            for (int i = 0; i < convertedTiles.Count; i++)
            {
                int row = i / TilesPerRow;
                int col = i % TilesPerRow;
                int x = col * TileWidthInUnits * TileSize;
                int y = row * OutputTileHeightInUnits * TileSize;

                ctx.DrawImage(convertedTiles[i], new Point(x, y), 1f);
            }
        });

        _logger?.Log($"[Structural Reconstruction] Placed {convertedTiles.Count} tiles ({convertedCount} RR→OIXYZA converted, {directCount} direct)");

        return outputImage;
    }

    /// <summary>
    /// Converts a structural tile with RR format roof to OIXYZA format output.
    /// Input: Roof is 2x2 (RR format), Wall is 2x2
    /// Output: 2x5 (2x3 OIXYZA + 2x2 wall)
    /// </summary>
    private Image<Rgba32> ConvertRRToOIXYZA(StructuralTileType structTile)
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
                rTiles[idx] = ImageComposer.CropRegion(roofImage, col * TileSize, row * TileSize, TileSize, TileSize);
            }
        }

        // Create converted roof in OIXYZA format (2x3 tiles)
        var convertedRoof = new Image<Rgba32>(TileWidthInUnits * TileSize, 3 * TileSize);

        convertedRoof.Mutate(ctx =>
        {
            // Row 0: O and I tiles
            var oTile = CreateOuterTile(rTiles);
            var iTile = CreateInnerTile(rTiles);
            ctx.DrawImage(oTile, new Point(0, 0), 1f);
            ctx.DrawImage(iTile, new Point(TileSize, 0), 1f);

            // Row 1: X and Y tiles (rTiles[0] and rTiles[1])
            ctx.DrawImage(rTiles[0], new Point(0, TileSize), 1f);
            ctx.DrawImage(rTiles[1], new Point(TileSize, TileSize), 1f);

            // Row 2: Z and A tiles (rTiles[2] and rTiles[3])
            ctx.DrawImage(rTiles[2], new Point(0, 2 * TileSize), 1f);
            ctx.DrawImage(rTiles[3], new Point(TileSize, 2 * TileSize), 1f);
        });

        // Combine converted roof (2x3) with wall (2x2) to get 2x5
        var outputImage = new Image<Rgba32>(TileWidthInUnits * TileSize, OutputTileHeightInUnits * TileSize);

        outputImage.Mutate(ctx =>
        {
            ctx.DrawImage(convertedRoof, new Point(0, 0), 1f);
            ctx.DrawImage(wallImage, new Point(0, 3 * TileSize), 1f);
        });

        return outputImage;
    }

    /// <summary>
    /// Combines roof (already in OIXYZA 2x3 format) with wall (2x2) directly.
    /// </summary>
    private Image<Rgba32> CombineRoofAndWall(StructuralTileType structTile)
    {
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
    /// Creates O tile from outer quarters of the 4 R tiles.
    /// </summary>
    private Image<Rgba32> CreateOuterTile(Image<Rgba32>[] rTiles)
    {
        var oTile = new Image<Rgba32>(TileSize, TileSize);

        oTile.Mutate(ctx =>
        {
            // Top-left quarter from rTiles[0]
            var tlQuarter = ImageComposer.CropRegion(rTiles[0], 0, 0, HalfTile, HalfTile);
            ctx.DrawImage(tlQuarter, new Point(0, 0), 1f);

            // Top-right quarter from rTiles[1]
            var trQuarter = ImageComposer.CropRegion(rTiles[1], HalfTile, 0, HalfTile, HalfTile);
            ctx.DrawImage(trQuarter, new Point(HalfTile, 0), 1f);

            // Bottom-left quarter from rTiles[2]
            var blQuarter = ImageComposer.CropRegion(rTiles[2], 0, HalfTile, HalfTile, HalfTile);
            ctx.DrawImage(blQuarter, new Point(0, HalfTile), 1f);

            // Bottom-right quarter from rTiles[3]
            var brQuarter = ImageComposer.CropRegion(rTiles[3], HalfTile, HalfTile, HalfTile, HalfTile);
            ctx.DrawImage(brQuarter, new Point(HalfTile, HalfTile), 1f);
        });

        return oTile;
    }

    /// <summary>
    /// Creates I tile from inner corners of the 4 R tiles, switched diagonally.
    /// </summary>
    private Image<Rgba32> CreateInnerTile(Image<Rgba32>[] rTiles)
    {
        var iTile = new Image<Rgba32>(TileSize, TileSize);

        iTile.Mutate(ctx =>
        {
            // Top-left quarter: bottom-right inner corner from rTiles[0]
            var tlQuarter = ImageComposer.CropRegion(rTiles[0], HalfTile, HalfTile, HalfTile, HalfTile);
            ctx.DrawImage(tlQuarter, new Point(0, 0), 1f);

            // Top-right quarter: bottom-left inner corner from rTiles[1]
            var trQuarter = ImageComposer.CropRegion(rTiles[1], 0, HalfTile, HalfTile, HalfTile);
            ctx.DrawImage(trQuarter, new Point(HalfTile, 0), 1f);

            // Bottom-left quarter: top-right inner corner from rTiles[2]
            var blQuarter = ImageComposer.CropRegion(rTiles[2], HalfTile, 0, HalfTile, HalfTile);
            ctx.DrawImage(blQuarter, new Point(0, HalfTile), 1f);

            // Bottom-right quarter: top-left inner corner from rTiles[3]
            var brQuarter = ImageComposer.CropRegion(rTiles[3], 0, 0, HalfTile, HalfTile);
            ctx.DrawImage(brQuarter, new Point(HalfTile, HalfTile), 1f);
        });

        return iTile;
    }

    private Image<Rgba32> GetTileImage(AbstractTileType tile)
    {
        return tile switch
        {
            TerraformingTileType terraformTile => terraformTile.Image.Clone(),
            StructuralTileType structTile => (structTile.Roof?.Image ?? structTile.Wall.Image).Clone(),
            BasicTileType basicTile => basicTile.Image.Clone(),
            _ => throw new ArgumentException($"Unknown tile type: {tile.GetType().Name}")
        };
    }
}
