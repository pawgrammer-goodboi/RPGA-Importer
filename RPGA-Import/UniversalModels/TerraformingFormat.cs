namespace RPGA_Import.UniversalModels;

/// <summary>
/// Defines the format/layout of a terraforming tile
/// </summary>
public enum TerraformingFormat
{
    /// <summary>
    /// Standard 2x3 format with 6 tiles:
    /// Outer, Inner, UpperLeft, UpperRight, LowerLeft, LowerRight
    /// </summary>
    Standard,

    /// <summary>
    /// RPG Maker roof format - 2x2 with 4 tiles:
    /// UpperLeft, UpperRight, LowerLeft, LowerRight
    /// </summary>
    RpgMakerRoof,

    /// <summary>
    /// Wall format - 2x2 with 4 tiles (same structure as RpgMakerRoof but semantically different):
    /// UpperLeft, UpperRight, LowerLeft, LowerRight
    /// </summary>
    Wall,

    /// <summary>
    /// Waterfall format - 2 tiles:
    /// Left, Right
    /// </summary>
    Waterfall
}
