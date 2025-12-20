namespace RPGA_Import.UniversalModels.Commands;

/// <summary>
/// Background type for message box display.
/// </summary>
public enum MessageBackgroundType
{
    /// <summary>
    /// Normal window background with frame.
    /// </summary>
    Window = 0,

    /// <summary>
    /// Dimmed background.
    /// </summary>
    Dim = 1,

    /// <summary>
    /// Transparent background.
    /// </summary>
    Transparent = 2
}

/// <summary>
/// Position of the message box on screen.
/// </summary>
public enum MessagePosition
{
    /// <summary>
    /// Top of the screen.
    /// </summary>
    Top = 0,

    /// <summary>
    /// Middle of the screen.
    /// </summary>
    Middle = 1,

    /// <summary>
    /// Bottom of the screen.
    /// </summary>
    Bottom = 2
}

/// <summary>
/// Universal command for displaying a message box with text.
/// Corresponds to RMMZ Show Text command (code 101) with text lines (code 401).
/// </summary>
public class UniversalMessageBoxCommand : UniversalCommand
{
    /// <summary>
    /// Name of the face image spritesheet (without extension).
    /// Empty string means no face image.
    /// </summary>
    public string FaceImageName { get; set; } = "";

    /// <summary>
    /// Index of the face within the spritesheet (0-7 for standard 4x2 layout).
    /// </summary>
    public int FaceImageIndex { get; set; }

    /// <summary>
    /// Background type for the message box.
    /// </summary>
    public MessageBackgroundType BackgroundType { get; set; } = MessageBackgroundType.Window;

    /// <summary>
    /// Position of the message box on screen.
    /// </summary>
    public MessagePosition Position { get; set; } = MessagePosition.Bottom;

    /// <summary>
    /// Speaker name displayed in the name box.
    /// Empty string means no name box.
    /// </summary>
    public string SpeakerName { get; set; } = "";

    /// <summary>
    /// Text lines to display in the message box.
    /// Each entry corresponds to one text line from code 401 commands.
    /// </summary>
    public List<string> TextLines { get; set; } = new();

    /// <summary>
    /// Gets the full message text as a single string with newlines.
    /// </summary>
    public string FullText => string.Join("\n", TextLines);
}
