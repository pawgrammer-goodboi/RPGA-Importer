using SixLabors.ImageSharp;
using RPGA_Import.UniversalModels;
using SixLabors.ImageSharp.PixelFormats;
using RPGA_Import.Input;
using static RPGA_Import.Common.TileConstants;

namespace RPGA_Import.Input.SheetProcessors;

/// <summary>
/// Processor for A3 tilesheet (Building/structure tiles)
/// Layout: 2x4 tiles per type
/// Top 2 rows are roof (2x2), bottom 2 rows are wall (2x2)
/// </summary>
public class A3SheetProcessor : BaseSheetProcessor
{
    public override TilesetSheetType SheetType => TilesetSheetType.A3;

    public override List<AbstractTileType> ExtractTiles(Image<Rgba32> image, int[] flagsArray)
    {
        var tiles = new List<AbstractTileType>();
        int tilesWide = image.Width / TileSize;
        int tilesHigh = image.Height / TileSize;
        int tileTypeIndex = 0;

        // Process in 2x4 clusters
        for (int row = 0; row < tilesHigh; row += 4)
        {
            for (int col = 0; col < tilesWide; col += 2)
            {
                // Extract roof (top 2 rows)
                var roofImage = ExtractImageRegion(
                    image,
                    col * TileSize,
                    row * TileSize,
                    2 * TileSize,
                    2 * TileSize
                );

                // Extract wall (bottom 2 rows)
                var wallImage = ExtractImageRegion(
                    image,
                    col * TileSize,
                    (row + 2) * TileSize,
                    2 * TileSize,
                    2 * TileSize
                );

                var flags = GetFlags(flagsArray, tileTypeIndex);

                var roof = new TerraformingTileType(
                    roofImage,
                    TerraformingFormat.RpgMakerRoof,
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
