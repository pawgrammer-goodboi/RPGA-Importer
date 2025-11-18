using SixLabors.ImageSharp;
using RPGA_Import.UniversalModels;
using SixLabors.ImageSharp.PixelFormats;
using RPGA_Import.Input;

namespace RPGA_Import.Input.SheetProcessors;

/// <summary>
/// Processor for basic tilesheet (A5, B, C, D, E)
/// Layout: 1x1 tile per type (48x48 pixels)
/// </summary>
public class BasicSheetProcessor : BaseSheetProcessor
{
    private readonly TilesetSheetType _sheetType;

    public override TilesetSheetType SheetType => _sheetType;

    public BasicSheetProcessor(TilesetSheetType sheetType)
    {
        _sheetType = sheetType;
    }

    public override List<AbstractTileType> ExtractTiles(Image<Rgba32> image, int[] flagsArray)
    {
        var tiles = new List<AbstractTileType>();
        int tilesWide = image.Width / TILE_SIZE;
        int tilesHigh = image.Height / TILE_SIZE;

        // Process each individual tile
        for (int row = 0; row < tilesHigh; row++)
        {
            for (int col = 0; col < tilesWide; col++)
            {
                var tileImage = ExtractImageRegion(
                    image,
                    col * TILE_SIZE,
                    row * TILE_SIZE,
                    TILE_SIZE,
                    TILE_SIZE
                );

                // Use 8-column-group layout for flag indexing
                var flags = GetFlagsForBasicTile(flagsArray, row, col, tilesHigh);

                tiles.Add(new BasicTileType(tileImage, flags));
            }
        }

        return tiles;
    }
}
