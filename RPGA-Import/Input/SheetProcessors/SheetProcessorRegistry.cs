using RPGA_Import.Common;

namespace RPGA_Import.Input.SheetProcessors;

/// <summary>
/// Registry for sheet processors. Provides access to the appropriate processor
/// for each tileset sheet type.
/// </summary>
/// <remarks>
/// This registry is registered with DI and allows easy extension by adding
/// new processors without modifying the extractor class.
/// </remarks>
public class SheetProcessorRegistry
{
    private readonly Dictionary<TilesetSheetType, ISheetProcessor> _processors;
    private readonly ILogger _logger;

    public SheetProcessorRegistry(ILogger logger)
    {
        _logger = logger;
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
    /// Gets the processor for a specific sheet type.
    /// </summary>
    /// <param name="sheetType">The sheet type to get a processor for</param>
    /// <returns>The appropriate processor, or a basic processor as fallback</returns>
    public ISheetProcessor GetProcessor(TilesetSheetType sheetType)
    {
        if (_processors.TryGetValue(sheetType, out var processor))
        {
            return processor;
        }

        _logger.Log($"No processor registered for sheet type {sheetType}, using basic processor");
        return new BasicSheetProcessor(sheetType);
    }

    /// <summary>
    /// Gets all registered sheet types.
    /// </summary>
    public IEnumerable<TilesetSheetType> RegisteredSheetTypes => _processors.Keys;
}
