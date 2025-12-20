namespace RPGA_Import.UniversalModels.Windows;

/// <summary>
/// How a background image should be rendered/stretched.
/// </summary>
public enum BackgroundRenderStrategy
{
    /// <summary>
    /// 9-slice rendering: corners stay fixed, edges stretch, center fills.
    /// </summary>
    NineSlice = 0,

    /// <summary>
    /// Simple stretch to fill the entire area.
    /// </summary>
    Stretch = 1,

    /// <summary>
    /// Tile the image to fill the area.
    /// </summary>
    Tile = 2
}

/// <summary>
/// Horizontal alignment options.
/// </summary>
public enum HorizontalAlign
{
    Left = 0,
    Center = 1,
    Right = 2
}

/// <summary>
/// Vertical alignment options.
/// </summary>
public enum VerticalAlign
{
    Top = 0,
    Center = 1,
    Bottom = 2
}
