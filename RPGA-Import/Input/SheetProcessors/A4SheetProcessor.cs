using SixLabors.ImageSharp;
using RPGA_Import.UniversalModels;
using SixLabors.ImageSharp.PixelFormats;
using RPGA_Import.Input;

namespace RPGA_Import.Input.SheetProcessors;

/// <summary>
/// Processor for A4 tilesheet (Wall tiles)
/// Layout: 2x5 tiles per type
/// Top 3 rows are terraforming (2x3), bottom 2 rows are wall (2x2)
/// </summary>
public class A4SheetProcessor : BaseSheetProcessor
{
    public override TilesetSheetType SheetType => TilesetSheetType.A4;

    public override List<AbstractTileType> ExtractTiles(Image<Rgba32> image, int[] flagsArray)
    {
        var tiles = new List<AbstractTileType>();
        int tilesWide = image.Width / TILE_SIZE;
        int tilesHigh = image.Height / TILE_SIZE;
        int tileTypeIndex = 0;

        // Process in 2x5 clusters
        for (int row = 0; row < tilesHigh; row += 5)
        {
            for (int col = 0; col < tilesWide; col += 2)
            {
                // Extract terraforming/roof (top 3 rows)
                var roofImage = ExtractImageRegion(
                    image,
                    col * TILE_SIZE,
                    row * TILE_SIZE,
                    2 * TILE_SIZE,
                    3 * TILE_SIZE
                );

                // Extract wall (bottom 2 rows)
                var wallImage = ExtractImageRegion(
                    image,
                    col * TILE_SIZE,
                    (row + 3) * TILE_SIZE,
                    2 * TILE_SIZE,
                    2 * TILE_SIZE
                );

                var flags = GetFlags(flagsArray, tileTypeIndex);

                var roof = new TerraformingTileType(
                    roofImage,
                    TerraformingFormat.Standard,
                    flags
                );

                var wall = new TerraformingTileType(
                    wallImage,
                    TerraformingFormat.Wall,
                    flags
                );

                tiles.Add(new StructuralTileType(roof, wall, flags));

                tileTypeIndex++;
            }
        }

        return tiles;
    }
}
