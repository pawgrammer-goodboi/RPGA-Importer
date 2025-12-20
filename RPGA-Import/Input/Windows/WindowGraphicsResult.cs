namespace RPGA_Import.Input.Windows;

/// <summary>
/// Result of extracting window graphics from an RMMZ windowskin.
/// </summary>
public class WindowGraphicsResult
{
    /// <summary>
    /// Path to the extracted 9-slice frame image (72x72 for 24px corners).
    /// Relative to Content folder.
    /// </summary>
    public string? FrameImagePath { get; set; }

    /// <summary>
    /// Path to the generated background image.
    /// Relative to Content folder.
    /// </summary>
    public string? BackgroundImagePath { get; set; }

    /// <summary>
    /// Path to the pause indicator sprite.
    /// Relative to Content folder.
    /// </summary>
    public string? PauseImagePath { get; set; }

    /// <summary>
    /// Color palette extracted from the windowskin (for \C[n] text codes).
    /// </summary>
    public string[] TextColorPalette { get; set; } = RmmzWindowConfig.TextColorPalette;

    /// <summary>
    /// Whether graphics extraction was successful.
    /// </summary>
    public bool IsEmpty => string.IsNullOrEmpty(FrameImagePath);

    /// <summary>
    /// Empty result when no windowskin is found.
    /// </summary>
    public static WindowGraphicsResult Empty => new();
}
