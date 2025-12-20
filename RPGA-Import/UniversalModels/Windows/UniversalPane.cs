namespace RPGA_Import.UniversalModels.Windows;

/// <summary>
/// A pane/background element in the universal window format.
/// Represents window frames and backgrounds.
/// </summary>
public class UniversalPane : UniversalWindowElement
{
    /// <summary>
    /// Path to the background image (relative to Content folder).
    /// </summary>
    public string? BackgroundImagePath { get; set; }

    /// <summary>
    /// How the background image should be rendered.
    /// </summary>
    public BackgroundRenderStrategy RenderStrategy { get; set; } = BackgroundRenderStrategy.NineSlice;

    /// <summary>
    /// Color mask/tint applied to the pane (RGBA, 0.0-1.0).
    /// </summary>
    public UniversalColor ColorMask { get; set; } = UniversalColor.White;

    /// <summary>
    /// Hue shift applied to the background (0.0-1.0).
    /// </summary>
    public float HueShift { get; set; }
}
