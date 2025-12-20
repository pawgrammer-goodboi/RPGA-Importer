namespace RPGA_Import.UniversalModels.Text;

/// <summary>
/// Base class for segments of rich text content.
/// A rich text string is composed of multiple segments - either literal text or commands.
/// </summary>
public abstract class UniversalTextSegment
{
}

/// <summary>
/// A segment containing literal text (no special formatting).
/// </summary>
public class TextLiteral : UniversalTextSegment
{
    public required string Text { get; init; }

    public override string ToString() => Text;
}

/// <summary>
/// A segment representing a variable reference that will be resolved at runtime.
/// Example: Display the value of game variable #5.
/// </summary>
public class VariableReference : UniversalTextSegment
{
    public required int VariableId { get; init; }

    public override string ToString() => $"[Variable:{VariableId}]";
}

/// <summary>
/// A segment representing a character/actor name reference.
/// Example: Display the name of actor #3.
/// </summary>
public class CharacterNameReference : UniversalTextSegment
{
    public required int CharacterId { get; init; }

    public override string ToString() => $"[Character:{CharacterId}]";
}

/// <summary>
/// A segment representing a party member name reference by position.
/// Example: Display the name of the 2nd party member.
/// </summary>
public class PartyMemberReference : UniversalTextSegment
{
    /// <summary>
    /// Zero-based party position index.
    /// </summary>
    public required int PartyIndex { get; init; }

    public override string ToString() => $"[Party:{PartyIndex}]";
}

/// <summary>
/// A segment that changes the text color for subsequent text.
/// </summary>
public class TextColorChange : UniversalTextSegment
{
    /// <summary>
    /// The color to apply, in hex format (e.g., "#ff0000").
    /// </summary>
    public required string HexColor { get; init; }

    public override string ToString() => $"[Color:{HexColor}]";
}

/// <summary>
/// A segment that displays an inline icon.
/// </summary>
public class InlineIcon : UniversalTextSegment
{
    public required int IconIndex { get; init; }

    public override string ToString() => $"[Icon:{IconIndex}]";
}

/// <summary>
/// A segment that changes the font size for subsequent text.
/// </summary>
public class FontSizeChange : UniversalTextSegment
{
    public required int Size { get; init; }

    public override string ToString() => $"[FontSize:{Size}]";
}

/// <summary>
/// A segment that pauses text display for a duration.
/// </summary>
public class WaitCommand : UniversalTextSegment
{
    /// <summary>
    /// Duration to wait.
    /// </summary>
    public required TimeSpan Duration { get; init; }

    public override string ToString() => $"[Wait:{Duration.TotalMilliseconds}ms]";
}

/// <summary>
/// A segment that pauses until player input.
/// </summary>
public class PauseForInput : UniversalTextSegment
{
    public override string ToString() => "[Pause]";
}

/// <summary>
/// A segment that displays the currency symbol/name.
/// </summary>
public class CurrencySymbol : UniversalTextSegment
{
    public override string ToString() => "[Currency]";
}

/// <summary>
/// A segment that enables instant text display (no character-by-character animation).
/// </summary>
public class InstantDisplayStart : UniversalTextSegment
{
    public override string ToString() => "[InstantStart]";
}

/// <summary>
/// A segment that ends instant text display, resuming normal animation.
/// </summary>
public class InstantDisplayEnd : UniversalTextSegment
{
    public override string ToString() => "[InstantEnd]";
}

/// <summary>
/// A segment that indicates the message should continue without waiting for input.
/// </summary>
public class AutoContinue : UniversalTextSegment
{
    public override string ToString() => "[AutoContinue]";
}
