namespace RPGA_Import.Input;

/// <summary>
/// Enumeration of RPG Maker tileset sheet types
/// Based on index in tileset: A1=0, A2=1, A3=2, A4=3, A5=4, B=5, C=6, D=7, E=8
/// </summary>
public enum TilesetSheetType
{
    A1 = 0,  // Animated water/waterfalls
    A2 = 1,  // Ground tiles
    A3 = 2,  // Building tiles
    A4 = 3,  // Wall tiles
    A5 = 4,  // Extra tiles
    B = 5,   // B sheet
    C = 6,   // C sheet
    D = 7,   // D sheet
    E = 8,   // E sheet
    Other = 99  // Unknown/other
}

/// <summary>
/// Extension methods for TilesetSheetType
/// </summary>
public static class TilesetSheetTypeExtensions
{
    /// <summary>
    /// Get sheet type from index in TilesetNames array.
    /// A1=0, A2=1, A3=2, A4=3, A5=4, B=5, C=6, D=7, E=8
    /// </summary>
    public static TilesetSheetType FromIndex(int index)
    {
        return index switch
        {
            0 => TilesetSheetType.A1,
            1 => TilesetSheetType.A2,
            2 => TilesetSheetType.A3,
            3 => TilesetSheetType.A4,
            4 => TilesetSheetType.A5,
            5 => TilesetSheetType.B,
            6 => TilesetSheetType.C,
            7 => TilesetSheetType.D,
            8 => TilesetSheetType.E,
            _ => TilesetSheetType.Other
        };
    }

    /// <summary>
    /// Detect sheet type from filename (fallback method).
    /// Looks for patterns like "_A1", "_A2", "_B", etc.
    /// Prefer FromIndex() when the array index is available.
    /// </summary>
    public static TilesetSheetType FromFileName(string fileName)
    {
        if (fileName.Contains("_A1")) return TilesetSheetType.A1;
        if (fileName.Contains("_A2")) return TilesetSheetType.A2;
        if (fileName.Contains("_A3")) return TilesetSheetType.A3;
        if (fileName.Contains("_A4")) return TilesetSheetType.A4;
        if (fileName.Contains("_A5")) return TilesetSheetType.A5;
        if (fileName.Contains("_B")) return TilesetSheetType.B;
        if (fileName.Contains("_C")) return TilesetSheetType.C;
        if (fileName.Contains("_D")) return TilesetSheetType.D;
        if (fileName.Contains("_E")) return TilesetSheetType.E;
        return TilesetSheetType.Other;
    }
}
