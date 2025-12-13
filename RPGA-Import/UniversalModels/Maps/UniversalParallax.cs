namespace RPGA_Import.UniversalModels.Maps;

/// <summary>
/// Represents parallax data in universal intermediate format.
/// Maps RPG Maker parallax settings to RPGA-compatible format.
/// </summary>
public class UniversalParallax
{
    /// <summary>
    /// The output file path for the parallax image, relative to Content folder.
    /// Example: "Parallax/RMMZ/Mountains.png"
    /// </summary>
    public string FilePath { get; set; } = "";

    /// <summary>
    /// Horizontal scroll speed for the parallax.
    /// If the parallax doesn't loop horizontally, this will be 0.
    /// </summary>
    public float ScrollSpeedX { get; set; }

    /// <summary>
    /// Vertical scroll speed for the parallax.
    /// If the parallax doesn't loop vertically, this will be 0.
    /// </summary>
    public float ScrollSpeedY { get; set; }

    /// <summary>
    /// Width of the parallax image in pixels
    /// </summary>
    public int Width { get; set; }

    /// <summary>
    /// Height of the parallax image in pixels
    /// </summary>
    public int Height { get; set; }

    /// <summary>
    /// Whether the parallax should be shown in the editor.
    /// Maps to RenderParallaxLayers setting in RPGA.
    /// </summary>
    public bool ShowInEditor { get; set; }

    /// <summary>
    /// Creates a UniversalParallax from RPG Maker map data.
    /// </summary>
    /// <param name="parallaxName">The parallax image name (without extension)</param>
    /// <param name="loopX">Whether the parallax loops horizontally</param>
    /// <param name="loopY">Whether the parallax loops vertically</param>
    /// <param name="scrollSx">Horizontal scroll speed from RPG Maker</param>
    /// <param name="scrollSy">Vertical scroll speed from RPG Maker</param>
    /// <param name="show">Whether to show the parallax in editor</param>
    /// <param name="width">Image width in pixels</param>
    /// <param name="height">Image height in pixels</param>
    /// <returns>A new UniversalParallax instance</returns>
    public static UniversalParallax FromRpgMaker(
        string parallaxName,
        bool loopX,
        bool loopY,
        int scrollSx,
        int scrollSy,
        bool show,
        int width,
        int height)
    {
        return new UniversalParallax
        {
            FilePath = $"Parallax/RMMZ/{parallaxName}.png",
            ScrollSpeedX = loopX ? scrollSx : 0,
            ScrollSpeedY = loopY ? scrollSy : 0,
            Width = width,
            Height = height,
            ShowInEditor = show
        };
    }

    public override string ToString()
    {
        return $"UniversalParallax({FilePath}, {Width}x{Height}, scroll=({ScrollSpeedX},{ScrollSpeedY}))";
    }
}
