namespace RPGA_Import.UniversalModels.Windows;

/// <summary>
/// An image/picture element in the universal window format.
/// Used for portraits, icons, and other graphics.
/// </summary>
public class UniversalImage : UniversalWindowElement
{
    /// <summary>
    /// Path to the image file (relative to Content folder).
    /// </summary>
    public string? ImagePath { get; set; }

    /// <summary>
    /// Source region within a sprite sheet (null = use entire image).
    /// Format: "X,Y,Width,Height"
    /// </summary>
    public string? SourceRegion { get; set; }

    /// <summary>
    /// Color tint applied to the image.
    /// </summary>
    public UniversalColor Tint { get; set; } = UniversalColor.White;

    /// <summary>
    /// Hue shift applied to the image (0.0-1.0).
    /// </summary>
    public float HueShift { get; set; }

    /// <summary>
    /// Whether to stretch the image to fill the element dimensions.
    /// </summary>
    public bool StretchToFit { get; set; }

    /// <summary>
    /// Horizontal alignment of the image within the element.
    /// </summary>
    public HorizontalAlign HAlign { get; set; } = HorizontalAlign.Center;

    /// <summary>
    /// Vertical alignment of the image within the element.
    /// </summary>
    public VerticalAlign VAlign { get; set; } = VerticalAlign.Center;

    /// <summary>
    /// Creates a source region string from coordinates.
    /// </summary>
    public static string CreateSourceRegion(int x, int y, int width, int height)
    {
        return $"{x},{y},{width},{height}";
    }
}
