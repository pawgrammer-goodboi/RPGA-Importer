namespace RPGA_Import.Input.Windows;

/// <summary>
/// Types of windows that can be processed from RMMZ.
/// </summary>
public enum WindowType
{
    Message,
    ChoiceList,
    NumberInput,
    EventItem,
    Gold,
    MapName,
    ScrollText,
    BattleLog
}

/// <summary>
/// RMMZ message window position types.
/// </summary>
public enum WindowPosition
{
    Top = 0,
    Middle = 1,
    Bottom = 2
}

/// <summary>
/// RMMZ window background types.
/// </summary>
public enum BackgroundType
{
    Normal = 0,     // Window frame visible
    Dim = 1,        // Dimmed background, no frame
    Transparent = 2 // Fully transparent
}

/// <summary>
/// Types of elements within a window.
/// </summary>
public enum ElementType
{
    Pane,
    Text,
    Portrait,
    NameBox
}

/// <summary>
/// Skin rendering strategy for RPGA panes.
/// </summary>
public enum SkinStrategyType
{
    Component = 0,  // 9-slice rendering (divide image into 3x3 grid)
    Stretch = 1     // Simple stretch to fill
}

/// <summary>
/// Horizontal text alignment.
/// </summary>
public enum HorizontalAlignment
{
    Left = 0,
    Center = 1,
    Right = 2
}

/// <summary>
/// Vertical text alignment.
/// </summary>
public enum VerticalAlignment
{
    Top = 0,
    Center = 1,
    Bottom = 2
}
