using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using RPGA_Import.Common;
using RPGA_Import.UniversalModels;
using static RPGA_Import.Common.TileConstants;

namespace RPGA_Import.Output.Reconstructors;

/// <summary>
/// Reconstructs basic tile sheets (A5, B, C, D, E).
/// These are simple 1x1 tiles arranged in rows.
/// </summary>
public class BasicTilesReconstructor
{
    private readonly ILogger? _logger;

    public BasicTilesReconstructor(ILogger? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// Reconstructs a basic tile sheet.
    /// </summary>
    /// <param name="tiles">Basic tiles to arrange</param>
    /// <param name="tilesPerRow">Number of tiles per row (8 for A5, 16 for B/C/D/E)</param>
    /// <returns>Reconstructed image</returns>
    public Image<Rgba32> Reconstruct(List<AbstractTileType> tiles, int tilesPerRow)
    {
        if (tiles.Count == 0)
            return new Image<Rgba32>(TileSize, TileSize);

        int numRows = (tiles.Count + tilesPerRow - 1) / tilesPerRow;

        int outputWidth = tilesPerRow * TileSize;
        int outputHeight = numRows * TileSize;

        var outputImage = new Image<Rgba32>(outputWidth, outputHeight);

        outputImage.Mutate(ctx =>
        {
            for (int i = 0; i < tiles.Count; i++)
            {
                int row = i / tilesPerRow;
                int col = i % tilesPerRow;
                int x = col * TileSize;
                int y = row * TileSize;

                var tileImage = GetTileImage(tiles[i]);
                ctx.DrawImage(tileImage, new Point(x, y), 1f);
            }
        });

        _logger?.Log($"[Basic Tiles Reconstruction] Placed {tiles.Count} tiles");

        return outputImage;
    }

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
