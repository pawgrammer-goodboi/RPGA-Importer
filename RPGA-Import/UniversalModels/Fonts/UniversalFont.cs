namespace RPGA_Import.UniversalModels.Fonts;

/// <summary>
/// Represents a font family in universal intermediate format.
/// Contains references to font files for different styles (regular, bold, italic, bold-italic).
/// </summary>
public class UniversalFont
{
    /// <summary>
    /// The source folder where the font files were found.
    /// </summary>
    public string SourceFolder { get; set; } = "";

    /// <summary>
    /// The name of the font family.
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// The filename of the regular/normal font file, or null if not available.
    /// </summary>
    public string? RegularFileName { get; set; }

    /// <summary>
    /// The filename of the bold font file, or null if not available.
    /// </summary>
    public string? BoldFileName { get; set; }

    /// <summary>
    /// The filename of the italic font file, or null if not available.
    /// </summary>
    public string? ItalicFileName { get; set; }

    /// <summary>
    /// The filename of the bold-italic font file, or null if not available.
    /// </summary>
    public string? BoldItalicFileName { get; set; }

    /// <summary>
    /// Whether the font requires conversion from WOFF to TTF.
    /// </summary>
    public bool RequiresConversion { get; set; }
}
