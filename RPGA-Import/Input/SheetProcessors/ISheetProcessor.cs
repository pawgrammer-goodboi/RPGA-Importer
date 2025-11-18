using SixLabors.ImageSharp;
using RPGA_Import.UniversalModels;
using SixLabors.ImageSharp.PixelFormats;
using RPGA_Import.Input;

namespace RPGA_Import.Input.SheetProcessors;

/// <summary>
/// Interface for processing a specific RPG Maker tilesheet type
/// </summary>
public interface ISheetProcessor
{
    /// <summary>
    /// Extract universal tiles from a tilesheet image
    /// </summary>
    /// <param name="image">The source tilesheet image</param>
    /// <param name="flagsArray">The flags array from the tileset data</param>
    /// <returns>List of extracted universal tile types</returns>
    List<AbstractTileType> ExtractTiles(Image<Rgba32> image, int[] flagsArray);

    /// <summary>
    /// The sheet type this processor handles
    /// </summary>
    TilesetSheetType SheetType { get; }
}
