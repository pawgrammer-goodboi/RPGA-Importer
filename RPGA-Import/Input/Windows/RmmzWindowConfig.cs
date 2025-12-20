namespace RPGA_Import.Input.Windows;

/// <summary>
/// Hardcoded window configurations that match RMMZ's built-in window system.
/// RMMZ windows are hardcoded in the engine, so we define them statically here.
/// </summary>
public static class RmmzWindowConfig
{
    /// <summary>
    /// RMMZ standard screen dimensions.
    /// </summary>
    public const int ScreenWidth = 816;
    public const int ScreenHeight = 624;

    /// <summary>
    /// Standard RMMZ face/portrait dimensions.
    /// </summary>
    public const int FaceWidth = 144;
    public const int FaceHeight = 144;

    /// <summary>
    /// Standard RMMZ line height.
    /// </summary>
    public const int LineHeight = 36;

    /// <summary>
    /// Standard RMMZ window padding.
    /// </summary>
    public const int WindowPadding = 12;

    /// <summary>
    /// Standard RMMZ window margin.
    /// </summary>
    public const int WindowMargin = 4;

    /// <summary>
    /// Default main font filename used by RMMZ (rmmz-mainfont).
    /// Located in fonts/ folder of the project.
    /// </summary>
    public const string MainFontFilename = "mplus-1m-regular.woff";

    /// <summary>
    /// Default main font size in RMMZ (pixels).
    /// From $dataSystem.advanced.fontSize.
    /// </summary>
    public const int MainFontSizePixels = 26;

    /// <summary>
    /// Conversion factor from pixels to points.
    /// </summary>
    public const float PixelsToPointsFactor = 1.3333f;

    /// <summary>
    /// Default main font size for RPGA (points).
    /// Converted from RMMZ pixels: 26px * 1.3333 ≈ 35pt.
    /// </summary>
    public static readonly int MainFontSize = (int)Math.Round(MainFontSizePixels * PixelsToPointsFactor);

    /// <summary>
    /// Message window configuration (matches RMMZ Scene_Message + Window_Message).
    /// Shows text messages during events with optional name box and portrait.
    /// </summary>
    public static readonly WindowDefinition MessageWindow = new()
    {
        Name = "Message",
        Type = WindowType.Message,
        Position = WindowPosition.Bottom,
        BackgroundType = BackgroundType.Normal,
        LineCount = 4,
        LineHeight = LineHeight,
        Padding = WindowPadding,
        Margin = WindowMargin,
        Elements =
        [
            // Name box pane (appears above message window when speaker name is set)
            new ElementDefinition
            {
                Name = "Name Pane",
                Type = ElementType.Pane,
                RelativeX = 0.05f,
                RelativeY = -0.12f,  // Positioned above the main window
                RelativeWidth = 0.2f,
                RelativeHeight = 0.1f,
                FitToContent = true
            },
            // Main message pane
            new ElementDefinition
            {
                Name = "Main Pane",
                Type = ElementType.Pane,
                RelativeX = 0.0f,
                RelativeY = 0.0f,
                RelativeWidth = 1.0f,
                RelativeHeight = 1.0f
            },
            // Header text (speaker name)
            new ElementDefinition
            {
                Name = "Header",
                Type = ElementType.Text,
                RelativeX = 0.05f,
                RelativeY = -0.12f,
                RelativeWidth = 0.2f,
                RelativeHeight = 0.1f
            },
            // Body text (message content)
            new ElementDefinition
            {
                Name = "Body",
                Type = ElementType.Text,
                RelativeX = 0.18f,  // Offset for portrait space
                RelativeY = 0.05f,
                RelativeWidth = 0.75f,
                RelativeHeight = 0.9f
            },
            // Portrait image
            new ElementDefinition
            {
                Name = "Portrait",
                Type = ElementType.Portrait,
                RelativeX = 0.02f,
                RelativeY = 0.05f,
                RelativeWidth = 0.15f,
                RelativeHeight = 0.9f,
                PixelWidth = FaceWidth,
                PixelHeight = FaceHeight
            }
        ]
    };

    /// <summary>
    /// RMMZ windowskin color palette (extracted from Window.png rows 96-127).
    /// These are the colors used by \C[n] escape codes.
    /// Standard palette has 32 colors (8x4 grid at 96×96 to 192×128 in windowskin).
    /// </summary>
    public static readonly string[] TextColorPalette =
    [
        "#ffffff",  // 0: White (default)
        "#88c0f0",  // 1: Light Blue
        "#f89060",  // 2: Orange
        "#78c850",  // 3: Green
        "#88e0f0",  // 4: Cyan
        "#f0c000",  // 5: Yellow
        "#f87858",  // 6: Red
        "#c0a0e0",  // 7: Purple
        "#f0f0f0",  // 8: Light Gray
        "#3050c8",  // 9: Blue
        "#f87850",  // 10: Dark Orange
        "#e0c048",  // 11: Gold
        "#60a0b8",  // 12: Teal
        "#b0b850",  // 13: Olive
        "#606898",  // 14: Dark Blue
        "#c8c0d0",  // 15: Light Purple
        "#d0d0d0",  // 16: Gray
        "#4080c0",  // 17: Medium Blue
        "#e08040",  // 18: Brown
        "#40b040",  // 19: Dark Green
        "#40c0f0",  // 20: Sky Blue
        "#e0a000",  // 21: Dark Yellow
        "#e06058",  // 22: Pink
        "#a080c0",  // 23: Lavender
        "#b8b8b8",  // 24: Medium Gray
        "#2030a0",  // 25: Navy
        "#c06040",  // 26: Dark Red
        "#c0a020",  // 27: Dark Gold
        "#408080",  // 28: Dark Teal
        "#909040",  // 29: Dark Olive
        "#404878",  // 30: Midnight Blue
        "#a8a0b8",  // 31: Pale Purple
    ];

    /// <summary>
    /// Default window tone (RGBA values from 0-1).
    /// RMMZ default $gameSystem.windowTone() is [0, 0, 0] meaning no color modification.
    /// The window colors come from the windowskin image itself.
    /// White (1,1,1,1) means no tint/mask modification to the extracted graphics.
    /// </summary>
    public static readonly (float R, float G, float B, float A) DefaultWindowTint =
        (1.0f, 1.0f, 1.0f, 1.0f);
}
