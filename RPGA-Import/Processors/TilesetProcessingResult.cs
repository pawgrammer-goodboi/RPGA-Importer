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
    /// Row index in the spritesheet (0-based, increases downward)
    /// </summary>
    public int TileRow { get; set; }

    /// <summary>
    /// Column index in the spritesheet (0-based, increases rightward)
    /// </summary>
    public int TileColumn { get; set; }

    public UniversalTileMapping(AbstractTileType tileType, string spritesheetPath, int tileRow, int tileColumn)
    {
        TileType = tileType;
        SpritesheetPath = spritesheetPath;
        TileRow = tileRow;
        TileColumn = tileColumn;
    }

    public override string ToString()
    {
        return $"{TileType} at ({TileRow},{TileColumn}) in {Path.GetFileName(SpritesheetPath)}";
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
    /// Original tileset name from source
    /// </summary>
    public string SourceTilesetName { get; set; }

    /// <summary>
    /// Original tileset ID from source
    /// </summary>
    public int SourceTilesetId { get; set; }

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
    }
}
