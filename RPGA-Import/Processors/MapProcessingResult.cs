using RPGA_Import.Input.Maps;
using RPGA_Import.UniversalModels.Maps;

namespace RPGA_Import.Processors;

/// <summary>
/// Result of processing a single map
/// </summary>
public class MapProcessingResult
{
    /// <summary>
    /// The universal map representation
    /// </summary>
    public UniversalMap UniversalMap { get; set; }

    /// <summary>
    /// The source map ID
    /// </summary>
    public int SourceMapId { get; set; }

    /// <summary>
    /// The map name
    /// </summary>
    public string MapName { get; set; }

    /// <summary>
    /// The source tileset ID used by this map
    /// </summary>
    public int SourceTilesetId { get; set; }

    public MapProcessingResult(UniversalMap universalMap, int sourceMapId, string mapName, int sourceTilesetId)
    {
        UniversalMap = universalMap;
        SourceMapId = sourceMapId;
        MapName = mapName;
        SourceTilesetId = sourceTilesetId;
    }

    public override string ToString()
    {
        return $"MapProcessingResult(id={SourceMapId}, name='{MapName}', tileset={SourceTilesetId})";
    }
}

/// <summary>
/// Result of processing all maps
/// </summary>
public class AllMapsProcessingResult
{
    /// <summary>
    /// All processed maps, keyed by source map ID
    /// </summary>
    public Dictionary<int, MapProcessingResult> Maps { get; set; } = new Dictionary<int, MapProcessingResult>();

    /// <summary>
    /// The original map info data from RPG Maker (for hierarchy)
    /// </summary>
    public List<RpgMakerMapInfo?> MapInfos { get; set; } = new List<RpgMakerMapInfo?>();

    /// <summary>
    /// Maps source tileset IDs to output tileset indices.
    /// Empty tilesets are skipped, so output indices may not match source IDs.
    /// </summary>
    public Dictionary<int, int> TilesetIdToOutputIndex { get; set; } = new Dictionary<int, int>();

    /// <summary>
    /// Portrait processing results (for face image path lookup during reconstruction)
    /// </summary>
    public PortraitProcessingResult? PortraitResults { get; set; }

    /// <summary>
    /// Text color palette for RMMZ text code conversion (from windowskin)
    /// </summary>
    public string[] TextColorPalette { get; set; } = [];

    /// <summary>
    /// Number of maps successfully processed
    /// </summary>
    public int SuccessCount => Maps.Count;

    /// <summary>
    /// Total number of tiles across all maps
    /// </summary>
    public int TotalTiles => Maps.Values.Sum(m => m.UniversalMap.TotalNonEmptyTiles());

    /// <summary>
    /// Whether any map has a parallax that should be shown in editor
    /// </summary>
    public bool HasVisibleParallax => Maps.Values.Any(m => m.UniversalMap.Parallax?.ShowInEditor == true);
}
