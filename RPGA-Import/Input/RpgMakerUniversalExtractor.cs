using SixLabors.ImageSharp;
using RPGA_Import.UniversalModels;
using SixLabors.ImageSharp.PixelFormats;
using RPGA_Import.Input.SheetProcessors;

namespace RPGA_Import.Input;

/// <summary>
/// Extracts universal tile types from RPG Maker tilesheet images
/// Uses specialized processors for each sheet type
/// </summary>
public class RpgMakerUniversalExtractor
{
    private readonly Dictionary<TilesetSheetType, ISheetProcessor> _processors;

    public RpgMakerUniversalExtractor()
    {
        _processors = new Dictionary<TilesetSheetType, ISheetProcessor>
        {
            { TilesetSheetType.A1, new A1SheetProcessor() },
            { TilesetSheetType.A2, new A2SheetProcessor() },
            { TilesetSheetType.A3, new A3SheetProcessor() },
            { TilesetSheetType.A4, new A4SheetProcessor() },
            { TilesetSheetType.A5, new BasicSheetProcessor(TilesetSheetType.A5) },
            { TilesetSheetType.B, new BasicSheetProcessor(TilesetSheetType.B) },
            { TilesetSheetType.C, new BasicSheetProcessor(TilesetSheetType.C) },
            { TilesetSheetType.D, new BasicSheetProcessor(TilesetSheetType.D) },
            { TilesetSheetType.E, new BasicSheetProcessor(TilesetSheetType.E) },
            { TilesetSheetType.Other, new BasicSheetProcessor(TilesetSheetType.Other) }
        };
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

        if (_processors.TryGetValue(sheetType, out var processor))
        {
            return processor.ExtractTiles(image, flagsArray);
        }

        // Fallback to basic processor for unknown sheet types
        var basicProcessor = new BasicSheetProcessor(sheetType);
        return basicProcessor.ExtractTiles(image, flagsArray);
    }
}
