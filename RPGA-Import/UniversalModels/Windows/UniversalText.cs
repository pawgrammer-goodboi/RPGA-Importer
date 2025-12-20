namespace RPGA_Import.UniversalModels.Windows;

/// <summary>
/// A text element in the universal window format.
/// </summary>
public class UniversalText : UniversalWindowElement
{
    /// <summary>
    /// The text content (plain text - escape codes are handled separately).
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Template text (original/default value).
    /// </summary>
    public string Template { get; set; } = string.Empty;

    /// <summary>
    /// Font settings for this text element.
    /// </summary>
    public UniversalFontSettings Font { get; set; } = new();

    /// <summary>
    /// Horizontal text alignment.
    /// </summary>
    public HorizontalAlign HAlign { get; set; } = HorizontalAlign.Left;

    /// <summary>
    /// Vertical text alignment.
    /// </summary>
    public VerticalAlign VAlign { get; set; } = VerticalAlign.Top;

    /// <summary>
    /// Whether text should wrap to fit the container.
    /// </summary>
    public bool WordWrap { get; set; } = true;

    /// <summary>
    /// Delay between each character being displayed (for typewriter effect).
    /// TimeSpan.Zero = instant display.
    /// </summary>
    public TimeSpan CharacterDelay { get; set; } = TimeSpan.Zero;
}

/// <summary>
/// Font settings for text elements.
/// </summary>
public class UniversalFontSettings
{
    /// <summary>
    /// Font family name or index.
    /// </summary>
    public string Family { get; set; } = string.Empty;

    /// <summary>
    /// Font family index (0 = default system font).
    /// </summary>
    public int FamilyIndex { get; set; }

    /// <summary>
    /// Font size in pixels.
    /// </summary>
    public int Size { get; set; } = 26;

    /// <summary>
    /// Text color.
    /// </summary>
    public UniversalColor TextColor { get; set; } = UniversalColor.White;

    /// <summary>
    /// Outline/shadow color.
    /// </summary>
    public UniversalColor OutlineColor { get; set; } = UniversalColor.Black;

    /// <summary>
    /// Whether to use drop shadow.
    /// </summary>
    public bool UseShadow { get; set; } = true;

    /// <summary>
    /// Drop shadow offset.
    /// </summary>
    public (float X, float Y) ShadowOffset { get; set; } = (1f, 1f);

    /// <summary>
    /// Whether text is bold.
    /// </summary>
    public bool IsBold { get; set; }

    /// <summary>
    /// Whether text is italic.
    /// </summary>
    public bool IsItalic { get; set; }

    /// <summary>
    /// Whether text is underlined.
    /// </summary>
    public bool IsUnderlined { get; set; }

    /// <summary>
    /// Whether text has strikethrough.
    /// </summary>
    public bool IsStrikethrough { get; set; }
}
