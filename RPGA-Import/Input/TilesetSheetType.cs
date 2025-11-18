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
