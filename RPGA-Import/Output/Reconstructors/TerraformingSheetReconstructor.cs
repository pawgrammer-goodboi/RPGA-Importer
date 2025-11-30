using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using RPGA_Import.Common;
using RPGA_Import.UniversalModels;
using static RPGA_Import.Common.TileConstants;

namespace RPGA_Import.Output.Reconstructors;

/// <summary>
/// Reconstructs terraforming tile sheets in 8-per-row layout.
/// Can append additional terraforming tiles (e.g., extracted from animated sheets).
///
/// This reconstructor works with universal tile types (TerraformingTileType)
/// and has no knowledge of input formats like RPG Maker sheet types.
/// </summary>
public class TerraformingSheetReconstructor
{
    private const int TilesPerRow = 8;
    private const int TileWidthInUnits = 2;  // Each terraforming tile is 2x3
    private const int TileHeightInUnits = 3;

    private readonly ILogger? _logger;

    public TerraformingSheetReconstructor(ILogger? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// Reconstructs a terraforming tile sheet from universal tiles.
    /// </summary>
    /// <param name="tiles">Primary terraforming tiles</param>
    /// <param name="additionalTiles">Optional additional tiles to append (e.g., from animated sheet)</param>
    /// <returns>Reconstructed terraforming sheet image</returns>
    public Image<Rgba32> Reconstruct(
        List<AbstractTileType> tiles,
        List<TerraformingTileType>? additionalTiles)
    {
        var allTiles = new List<AbstractTileType>();

        // Add primary tiles first
        allTiles.AddRange(tiles);

        // Add additional tiles at the end (if any)
        if (additionalTiles != null)
            allTiles.AddRange(additionalTiles);

        // Layout: 8 tile types per row, each tile is 2x3 tiles
        int numRows = (allTiles.Count + TilesPerRow - 1) / TilesPerRow;

        int outputWidth = TilesPerRow * TileWidthInUnits * TileSize;  // 768 pixels
        int outputHeight = numRows * TileHeightInUnits * TileSize;

        var outputImage = new Image<Rgba32>(outputWidth, outputHeight);

        outputImage.Mutate(ctx =>
        {
            for (int i = 0; i < allTiles.Count; i++)
            {
                int row = i / TilesPerRow;
                int col = i % TilesPerRow;
                int x = col * TileWidthInUnits * TileSize;
                int y = row * TileHeightInUnits * TileSize;

                var tileImage = GetTileImage(allTiles[i]);
                ctx.DrawImage(tileImage, new Point(x, y), 1f);
            }
        });

        _logger?.Log($"[Terraforming Reconstruction] Placed {allTiles.Count} tiles ({additionalTiles?.Count ?? 0} additional)");

        return outputImage;
    }

    private Image<Rgba32> GetTileImage(AbstractTileType tile)
    {
        return tile switch
        {
            TerraformingTileType terraformTile => terraformTile.Image.Clone(),
            BasicTileType basicTile => basicTile.Image.Clone(),
            AnimatedTileType animTile => StackAnimationFrames(animTile),
            _ => throw new ArgumentException($"Unknown tile type: {tile.GetType().Name}")
        };
    }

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
}
