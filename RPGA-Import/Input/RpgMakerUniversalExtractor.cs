using SixLabors.ImageSharp;
using RPGA_Import.UniversalModels;
using SixLabors.ImageSharp.PixelFormats;
using RPGA_Import.Input.SheetProcessors;

namespace RPGA_Import.Input;

/// <summary>
/// Extracts universal tile types from RPG Maker tilesheet images.
/// Uses the SheetProcessorRegistry to get specialized processors for each sheet type.
/// </summary>
public class RpgMakerUniversalExtractor
{
    private readonly SheetProcessorRegistry _processorRegistry;

    public RpgMakerUniversalExtractor(SheetProcessorRegistry processorRegistry)
    {
        _processorRegistry = processorRegistry;
    }

    /// <summary>
    /// Extract universal tile types from an RPG Maker tilesheet
    /// </summary>
    public List<AbstractTileType> ExtractUniversalTiles(
        string inputPngPath,
        TilesetSheetType sheetType,
        int[] flagsArray)
    {
        using var image = Image.Load<Rgba32>(inputPngPath);
        var processor = _processorRegistry.GetProcessor(sheetType);
        return processor.ExtractTiles(image, flagsArray);
    }
}
