namespace RPGA_Import.Input.Windows;

/// <summary>
/// Definition of a window layout from RMMZ.
/// </summary>
public class WindowDefinition
{
    public required string Name { get; init; }
    public WindowType Type { get; init; }
    public WindowPosition Position { get; init; } = WindowPosition.Bottom;
    public BackgroundType BackgroundType { get; init; } = BackgroundType.Normal;

    /// <summary>Number of text lines the window displays.</summary>
    public int LineCount { get; init; } = 4;

    /// <summary>Height of each line in pixels (RMMZ default: 36).</summary>
    public int LineHeight { get; init; } = 36;

    /// <summary>Inner padding between frame and content (RMMZ default: 12).</summary>
    public int Padding { get; init; } = 12;

    /// <summary>Outer margin around the window (RMMZ default: 4).</summary>
    public int Margin { get; init; } = 4;

    /// <summary>Child elements within this window.</summary>
    public ElementDefinition[] Elements { get; init; } = [];
}

/// <summary>
/// Definition of an element within a window.
/// </summary>
public class ElementDefinition
{
    public required string Name { get; init; }
    public ElementType Type { get; init; }

    // Relative positioning (0.0 - 1.0, relative to parent window)
    public float RelativeX { get; init; }
    public float RelativeY { get; init; }
    public float RelativeWidth { get; init; }
    public float RelativeHeight { get; init; }

    // Pixel sizing (for fixed-size elements like portraits)
    public int PixelWidth { get; init; }
    public int PixelHeight { get; init; }

    /// <summary>If true, element resizes to fit its content.</summary>
    public bool FitToContent { get; init; }
}
