using RPGA_Import.Input.Windows;

namespace RPGA_Import.UniversalModels.Windows;

/// <summary>
/// Universal representation of a window/UI panel.
/// Bridges RMMZ window definitions and RPGA UserInterface format.
/// </summary>
public class UniversalWindow
{
    /// <summary>Unique identifier for this window.</summary>
    public Guid Id { get; set; }

    /// <summary>Window name for identification.</summary>
    public required string Name { get; init; }

    /// <summary>Type of window (Message, ChoiceList, etc.).</summary>
    public WindowType Type { get; init; }

    // Positioning (relative to screen, 0.0-1.0)

    /// <summary>X position relative to screen width.</summary>
    public float RelativeX { get; set; }

    /// <summary>Y position relative to screen height.</summary>
    public float RelativeY { get; set; }

    /// <summary>Width relative to screen width.</summary>
    public float RelativeWidth { get; set; } = 1.0f;

    /// <summary>Height relative to screen height.</summary>
    public float RelativeHeight { get; set; } = 0.28f;

    // Window appearance

    /// <summary>Path to the 9-slice frame image (relative to Content).</summary>
    public string? FrameImagePath { get; set; }

    /// <summary>Path to the background image (relative to Content).</summary>
    public string? BackgroundImagePath { get; set; }

    /// <summary>Color tint applied to the window.</summary>
    public UniversalColor TintColor { get; set; } = new(0.137f, 0.514f, 1.0f, 0.56f);

    /// <summary>Overall window opacity (0.0-1.0).</summary>
    public float Opacity { get; set; } = 1.0f;

    /// <summary>Background rendering type.</summary>
    public BackgroundType BackgroundType { get; set; } = BackgroundType.Normal;

    // Child elements

    /// <summary>Elements contained within this window.</summary>
    public List<UniversalWindowElement> Elements { get; init; } = [];

    // Transitions

    /// <summary>Duration of enter transition.</summary>
    public TimeSpan EnterDuration { get; set; } = TimeSpan.FromSeconds(0.1);

    /// <summary>Duration of exit transition.</summary>
    public TimeSpan ExitDuration { get; set; } = TimeSpan.FromSeconds(0.1);

    /// <summary>
    /// Gets an element by name.
    /// </summary>
    public T? GetElement<T>(string name) where T : UniversalWindowElement
    {
        return Elements.OfType<T>().FirstOrDefault(e => e.Name == name);
    }

    /// <summary>
    /// Gets all elements of a specific type.
    /// </summary>
    public IEnumerable<T> GetElements<T>() where T : UniversalWindowElement
    {
        return Elements.OfType<T>();
    }
}
