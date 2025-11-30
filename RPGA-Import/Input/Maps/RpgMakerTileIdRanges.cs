namespace RPGA_Import.Input.Maps;

/// <summary>
/// Constants defining RPG Maker MZ tile ID ranges for each tileset sheet type.
/// Tile IDs in map data reference tiles by these ranges.
/// </summary>
public static class RpgMakerTileIdRanges
{
    // Basic tileset sheets (B, C, D, E) - single tiles, no autotile
    public const int B_Start = 0;
    public const int B_End = 255;

    public const int C_Start = 256;
    public const int C_End = 511;

    public const int D_Start = 512;
    public const int D_End = 767;

    public const int E_Start = 768;
    public const int E_End = 1023;

    // Reserved range (unused)
    public const int Reserved_Start = 1024;
    public const int Reserved_End = 1535;

    // A5 - Basic tiles (no autotile)
    public const int A5_Start = 1536;
    public const int A5_End = 1663;

    // A1 - Animated water/terraforming (autotile: floor for water, waterfall for waterfalls)
    public const int A1_Start = 2048;
    public const int A1_End = 2815;

    // A2 - Ground terraforming (autotile: floor)
    public const int A2_Start = 2816;
    public const int A2_End = 4351;

    // A3 - Building exteriors (autotile: structural/roof)
    public const int A3_Start = 4352;
    public const int A3_End = 5887;

    // A4 - Walls (autotile: wall)
    public const int A4_Start = 5888;
    public const int A4_End = 8191;

    /// <summary>
    /// Number of tile IDs per autotile base (always 48, even for wall/waterfall)
    /// </summary>
    public const int AutotileIdSpan = 48;

    /// <summary>
    /// Determines the sheet type for a given RPG Maker tile ID
    /// </summary>
    public static TilesetSheetType? GetSheetType(int tileId)
    {
        return tileId switch
        {
            >= B_Start and <= B_End => TilesetSheetType.B,
            >= C_Start and <= C_End => TilesetSheetType.C,
            >= D_Start and <= D_End => TilesetSheetType.D,
            >= E_Start and <= E_End => TilesetSheetType.E,
            >= A5_Start and <= A5_End => TilesetSheetType.A5,
            >= A1_Start and <= A1_End => TilesetSheetType.A1,
            >= A2_Start and <= A2_End => TilesetSheetType.A2,
            >= A3_Start and <= A3_End => TilesetSheetType.A3,
            >= A4_Start and <= A4_End => TilesetSheetType.A4,
            _ => null // Reserved or invalid range
        };
    }

    /// <summary>
    /// Gets the starting tile ID for a sheet type
    /// </summary>
    public static int GetSheetStartId(TilesetSheetType sheetType)
    {
        return sheetType switch
        {
            TilesetSheetType.B => B_Start,
            TilesetSheetType.C => C_Start,
            TilesetSheetType.D => D_Start,
            TilesetSheetType.E => E_Start,
            TilesetSheetType.A5 => A5_Start,
            TilesetSheetType.A1 => A1_Start,
            TilesetSheetType.A2 => A2_Start,
            TilesetSheetType.A3 => A3_Start,
            TilesetSheetType.A4 => A4_Start,
            _ => throw new ArgumentOutOfRangeException(nameof(sheetType), sheetType, "Unknown sheet type")
        };
    }

    /// <summary>
    /// Checks if a tile ID is in an autotile range (A1-A4, excluding A5)
    /// </summary>
    public static bool IsAutotile(int tileId)
    {
        return tileId >= A1_Start && tileId <= A4_End;
    }

    /// <summary>
    /// Checks if a tile ID is a basic (non-autotile) tile
    /// </summary>
    public static bool IsBasicTile(int tileId)
    {
        return (tileId >= B_Start && tileId <= E_End) ||
               (tileId >= A5_Start && tileId <= A5_End);
    }

    /// <summary>
    /// Gets the base tile ID for an autotile.
    /// Calculates relative to the sheet's start offset, then floors to a multiple of 48.
    /// </summary>
    public static int GetAutotileBaseId(int tileId)
    {
        var sheetType = GetSheetType(tileId);
        if (sheetType == null)
            return tileId; // Not a recognized sheet type

        int sheetStart = GetSheetStartId(sheetType.Value);
        int relativeId = tileId - sheetStart;
        int autotileIndex = relativeId / AutotileIdSpan;
        return sheetStart + (autotileIndex * AutotileIdSpan);
    }

    /// <summary>
    /// Gets the autotile variant offset (0-47) from a tile ID.
    /// Calculates relative to the sheet's start offset.
    /// </summary>
    public static int GetAutotileOffset(int tileId)
    {
        var sheetType = GetSheetType(tileId);
        if (sheetType == null)
            return tileId % AutotileIdSpan; // Fallback to simple modulo

        int sheetStart = GetSheetStartId(sheetType.Value);
        int relativeId = tileId - sheetStart;
        return relativeId % AutotileIdSpan;
    }

    /// <summary>
    /// Gets the tile index within its sheet (0-based)
    /// For basic tiles, this is the direct index
    /// For autotiles, this is the index of the autotile type (not variant)
    /// </summary>
    public static int GetTileIndexInSheet(int tileId)
    {
        var sheetType = GetSheetType(tileId);
        if (sheetType == null)
            return -1;

        int startId = GetSheetStartId(sheetType.Value);
        int relativeId = tileId - startId;

        // For autotiles, divide by 48 to get the autotile type index
        if (IsAutotile(tileId))
        {
            return relativeId / AutotileIdSpan;
        }

        // For basic tiles, it's a direct index
        return relativeId;
    }
}
