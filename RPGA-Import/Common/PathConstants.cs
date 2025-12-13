namespace RPGA_Import.Common;

/// <summary>
/// Constants for file and directory paths used in RPG Maker MZ and RPGA projects.
/// Centralizes path patterns to ensure consistency and easier maintenance.
/// </summary>
public static class PathConstants
{
    // =========================================================================
    // RPG Maker MZ Project Structure
    // =========================================================================

    /// <summary>
    /// Data directory name within RPG Maker MZ project
    /// </summary>
    public const string RpgMakerDataDir = "data";

    /// <summary>
    /// Image directory name within RPG Maker MZ project
    /// </summary>
    public const string RpgMakerImgDir = "img";

    /// <summary>
    /// Tilesets subdirectory within img folder
    /// </summary>
    public const string TilesetsSubdir = "tilesets";

    /// <summary>
    /// Tilesets.json filename
    /// </summary>
    public const string TilesetsJsonFilename = "Tilesets.json";

    /// <summary>
    /// MapInfos.json filename
    /// </summary>
    public const string MapInfosJsonFilename = "MapInfos.json";

    /// <summary>
    /// Map file pattern (Map###.json)
    /// </summary>
    public const string MapFilePattern = "Map*.json";

    /// <summary>
    /// Map filename format string (use with string.Format or interpolation: $"Map{id:D3}.json")
    /// </summary>
    public const string MapFilenameFormat = "Map{0:D3}.json";

    /// <summary>
    /// RPG Maker MZ project file name
    /// </summary>
    public const string RmmzProjectFilename = "game.rmmzproject";

    // =========================================================================
    // RPGA Project Structure
    // =========================================================================

    /// <summary>
    /// Content directory name within RPGA project
    /// </summary>
    public const string ContentDir = "Content";

    /// <summary>
    /// RPGA project file name
    /// </summary>
    public const string RpgaProjectFilename = "RPG.project";

    /// <summary>
    /// Database JSON filename within Content
    /// </summary>
    public const string DatabaseJsonFilename = "Database.json";

    /// <summary>
    /// Tiles subdirectory within Content
    /// </summary>
    public const string TilesSubdir = "Tiles";

    /// <summary>
    /// RMMZ (RPG Maker MZ) subdirectory within Tiles - where converted tilesets go
    /// </summary>
    public const string RmmzSubdir = "RMMZ";

    /// <summary>
    /// Maps subdirectory within Content
    /// </summary>
    public const string MapsSubdir = "Maps";

    // =========================================================================
    // File Extensions and Suffixes
    // =========================================================================

    /// <summary>
    /// PNG file extension
    /// </summary>
    public const string PngExtension = ".png";

    /// <summary>
    /// JSON file extension
    /// </summary>
    public const string JsonExtension = ".json";

    /// <summary>
    /// Text file extension (for debug output)
    /// </summary>
    public const string TxtExtension = ".txt";

    /// <summary>
    /// Suffix for reconstructed tilesheets
    /// </summary>
    public const string ReconstructedSuffix = "_reconstructed";

    /// <summary>
    /// Suffix for tileset details JSON (debug mode)
    /// </summary>
    public const string DetailsSuffix = "_details";

    /// <summary>
    /// Suffix for universal tile metadata (debug mode)
    /// </summary>
    public const string UniversalSuffix = "_universal";

    /// <summary>
    /// Suffix for tileset JSON output
    /// </summary>
    public const string TilesetSuffix = "_Tileset";

    // =========================================================================
    // Helper Methods
    // =========================================================================

    /// <summary>
    /// Get the path to Tilesets.json within an RPG Maker MZ project
    /// </summary>
    public static string GetTilesetsJsonPath(string projectDir)
        => Path.Combine(projectDir, RpgMakerDataDir, TilesetsJsonFilename);

    /// <summary>
    /// Get the path to the tilesets image directory within an RPG Maker MZ project
    /// </summary>
    public static string GetTilesetsImgPath(string projectDir)
        => Path.Combine(projectDir, RpgMakerImgDir, TilesetsSubdir);

    /// <summary>
    /// Get the path to MapInfos.json within an RPG Maker MZ project
    /// </summary>
    public static string GetMapInfosPath(string projectDir)
        => Path.Combine(projectDir, RpgMakerDataDir, MapInfosJsonFilename);

    /// <summary>
    /// Get the path to the data directory within an RPG Maker MZ project
    /// </summary>
    public static string GetDataPath(string projectDir)
        => Path.Combine(projectDir, RpgMakerDataDir);

    /// <summary>
    /// Get the path to the game.rmmzproject file within an RPG Maker MZ project
    /// </summary>
    public static string GetRmmzProjectFilePath(string projectDir)
        => Path.Combine(projectDir, RmmzProjectFilename);

    /// <summary>
    /// Get the path to a specific map file within an RPG Maker MZ project
    /// </summary>
    public static string GetMapFilePath(string projectDir, int mapId)
        => Path.Combine(projectDir, RpgMakerDataDir, string.Format(MapFilenameFormat, mapId));

    /// <summary>
    /// Get the path to the Content directory within an RPGA project
    /// </summary>
    public static string GetContentPath(string projectDir)
        => Path.Combine(projectDir, ContentDir);

    /// <summary>
    /// Get the path to the RPG.project file within an RPGA project
    /// </summary>
    public static string GetProjectFilePath(string projectDir)
        => Path.Combine(projectDir, RpgaProjectFilename);

    /// <summary>
    /// Get the path to Database.json within an RPGA project
    /// </summary>
    public static string GetDatabasePath(string projectDir)
        => Path.Combine(projectDir, ContentDir, DatabaseJsonFilename);

    /// <summary>
    /// Get the path to the Maps directory within an RPGA project
    /// </summary>
    public static string GetMapsOutputPath(string projectDir)
        => Path.Combine(projectDir, ContentDir, MapsSubdir);

    /// <summary>
    /// Get the path to the RMMZ tiles directory within an RPGA project
    /// </summary>
    public static string GetRmmzTilesPath(string projectDir)
        => Path.Combine(projectDir, ContentDir, TilesSubdir, RmmzSubdir);

    /// <summary>
    /// Get the output folder path for a specific tileset
    /// </summary>
    public static string GetTilesetOutputPath(string projectDir, string sanitizedTilesetName)
        => Path.Combine(projectDir, ContentDir, TilesSubdir, RmmzSubdir, sanitizedTilesetName);

    /// <summary>
    /// Get the reconstructed image filename for a tileset sheet
    /// </summary>
    public static string GetReconstructedImageFilename(string tilesetFileName)
        => $"{tilesetFileName}{ReconstructedSuffix}{PngExtension}";

    /// <summary>
    /// Get the details JSON filename for a tileset sheet (debug mode)
    /// </summary>
    public static string GetDetailsJsonFilename(string tilesetFileName)
        => $"{tilesetFileName}{DetailsSuffix}{JsonExtension}";

    /// <summary>
    /// Get the universal metadata filename for a tileset (debug mode)
    /// </summary>
    public static string GetUniversalMetadataFilename(string tilesetFileName)
        => $"{tilesetFileName}{UniversalSuffix}{TxtExtension}";

    /// <summary>
    /// Get the tileset JSON filename
    /// </summary>
    public static string GetTilesetJsonFilename(string tilesetName)
        => $"{tilesetName}{TilesetSuffix}{JsonExtension}";
}
