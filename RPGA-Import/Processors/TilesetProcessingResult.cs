using MAR.Game.RPGCore.Models.Maps;
using RPGA_Import.Output;
using RPGA_Import.UniversalModels;

namespace RPGA_Import.Processors;

/// <summary>
/// Represents a Universal Tile's position in the output spritesheet
/// </summary>
public class UniversalTileMapping
{
    /// <summary>
    /// The universal tile type
    /// </summary>
    public AbstractTileType TileType { get; set; }

    /// <summary>
    /// The spritesheet/image file this tile is in
    /// </summary>
    public string SpritesheetPath { get; set; }

    /// <summary>
    /// Row index in the spritesheet (0-based, increases downward, in 48px units)
    /// </summary>
    public int TileRow { get; set; }

    /// <summary>
    /// Column index in the spritesheet (0-based, increases rightward, in 48px units)
    /// </summary>
    public int TileColumn { get; set; }

    /// <summary>
    /// Corner X coordinate (0-based, in 24px units)
    /// </summary>
    public int CornerX { get; set; }

    /// <summary>
    /// Corner Y coordinate (0-based, in 24px units)
    /// </summary>
    public int CornerY { get; set; }

    public UniversalTileMapping(AbstractTileType tileType, string spritesheetPath, int tileRow, int tileColumn, int cornerX, int cornerY)
    {
        TileType = tileType;
        SpritesheetPath = spritesheetPath;
        TileRow = tileRow;
        TileColumn = tileColumn;
        CornerX = cornerX;
        CornerY = cornerY;
    }

    public override string ToString()
    {
        return $"{TileType} at ({TileRow},{TileColumn}) corner({CornerX},{CornerY}) in {Path.GetFileName(SpritesheetPath)}";
    }
}

/// <summary>
/// Result of tileset processing containing file locations and database data
/// </summary>
public class TilesetProcessingResult
{
    /// <summary>
    /// The reconstructed Tileset object ready for database insertion
    /// </summary>
    public Tileset ReconstructedTileset { get; set; }

    /// <summary>
    /// Path to the output folder where tileset files were created
    /// </summary>
    public string OutputFolderPath { get; set; }

    /// <summary>
    /// List of all generated image files
    /// </summary>
    public List<string> GeneratedImageFiles { get; set; }

    /// <summary>
    /// List of all generated JSON files
    /// </summary>
    public List<string> GeneratedJsonFiles { get; set; }

    /// <summary>
    /// Mappings of Universal Tile Types to their positions in the output spritesheets
    /// </summary>
    public List<UniversalTileMapping> TileMappings { get; set; }

    /// <summary>
    /// Dictionary mapping RPG Maker tile IDs to resolved tiles.
    /// Key is the RPG Maker tile ID (base ID for autotiles).
    /// Used by map processing to resolve tile references.
    /// </summary>
    public Dictionary<int, ResolvedTile> TileIdDictionary { get; set; }

    /// <summary>
    /// Original tileset name from source
    /// </summary>
    public string SourceTilesetName { get; set; }

    /// <summary>
    /// Original tileset ID from source
    /// </summary>
    public int SourceTilesetId { get; set; }

    /// <summary>
    /// Shadow slot index for this tileset (null if no shadow slot).
    /// This is the RPGA slot index (0-2=Animated, 3-5=Terraforming, 6-8=Structural, 9+=Flat).
    /// </summary>
    public int? ShadowSlotIndex { get; set; }

    public TilesetProcessingResult(
        Tileset reconstructedTileset,
        string outputFolderPath,
        string sourceTilesetName,
        int sourceTilesetId)
    {
        ReconstructedTileset = reconstructedTileset;
        OutputFolderPath = outputFolderPath;
        SourceTilesetName = sourceTilesetName;
        SourceTilesetId = sourceTilesetId;
        GeneratedImageFiles = new List<string>();
        GeneratedJsonFiles = new List<string>();
        TileMappings = new List<UniversalTileMapping>();
        TileIdDictionary = new Dictionary<int, ResolvedTile>();
    }
}
