using SixLabors.ImageSharp;
using RPGA_Import.UniversalModels;
using SixLabors.ImageSharp.PixelFormats;
using RPGA_Import.Input;
using static RPGA_Import.Common.TileConstants;

namespace RPGA_Import.Input.SheetProcessors;

/// <summary>
/// Processor for A2 tilesheet (Ground/terraforming tiles)
/// Layout: 2x3 tiles per type
/// </summary>
public class A2SheetProcessor : BaseSheetProcessor
{
    public override TilesetSheetType SheetType => TilesetSheetType.A2;

    public override List<AbstractTileType> ExtractTiles(Image<Rgba32> image, int[] flagsArray)
    {
        var tiles = new List<AbstractTileType>();
        int tilesWide = image.Width / TileSize;
        int tilesHigh = image.Height / TileSize;
        int tileTypeIndex = 0;

        // Process in 2x3 clusters
        for (int row = 0; row < tilesHigh; row += 3)
        {
            for (int col = 0; col < tilesWide; col += 2)
            {
                var tileImage = ExtractImageRegion(
                    image,
                    col * TileSize,
                    row * TileSize,
                    2 * TileSize,
                    3 * TileSize
                );

                var flags = GetFlags(flagsArray, tileTypeIndex);

                tiles.Add(new TerraformingTileType(
                    tileImage,
                    TerraformingFormat.Standard,
                    flags
                ));

                tileTypeIndex++;
            }
        }

        return tiles;
    }
}
