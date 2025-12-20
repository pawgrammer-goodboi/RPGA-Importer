using System.Text;

namespace RPGA_Import.UniversalModels.Text;

/// <summary>
/// Represents rich text content as a sequence of segments.
/// Each segment is either literal text or a formatting/command element.
/// This format-agnostic representation can be converted to/from various
/// text systems (RMMZ escape codes, RPGA tags, etc.).
/// </summary>
public class UniversalRichText
{
    /// <summary>
    /// The ordered list of text segments that make up this rich text.
    /// </summary>
    public List<UniversalTextSegment> Segments { get; init; } = [];

    /// <summary>
    /// Creates an empty rich text instance.
    /// </summary>
    public static UniversalRichText Empty => new();

    /// <summary>
    /// Creates a rich text instance from plain text (no formatting).
    /// </summary>
    public static UniversalRichText FromPlainText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return Empty;

        return new UniversalRichText
        {
            Segments = [new TextLiteral { Text = text }]
        };
    }

    /// <summary>
    /// Gets whether this rich text contains any segments.
    /// </summary>
    public bool HasContent => Segments.Count > 0;

    /// <summary>
    /// Gets the plain text content with all formatting commands removed.
    /// </summary>
    public string ToPlainText()
    {
        return string.Concat(Segments.OfType<TextLiteral>().Select(s => s.Text));
    }

    /// <summary>
    /// Converts the rich text to RPGA format using TextMeshPro-style tags.
    /// </summary>
    /// <param name="currencyUnit">The currency unit string to use for currency symbols (default: "G")</param>
    /// <returns>Text with RPGA formatting tags</returns>
    public string ToRpgaString(string currencyUnit = "G")
    {
        if (!HasContent)
            return string.Empty;

        var sb = new StringBuilder();

        foreach (var segment in Segments)
        {
            var rpgaText = ConvertSegmentToRpga(segment, currencyUnit);
            if (rpgaText != null)
            {
                sb.Append(rpgaText);
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Converts a single segment to RPGA format.
    /// Uses TextMeshPro-style rich text tags.
    /// </summary>
    /// <param name="segment">The segment to convert</param>
    /// <param name="currencyUnit">The currency unit string to use for currency symbols</param>
    private static string? ConvertSegmentToRpga(UniversalTextSegment segment, string currencyUnit)
    {
        return segment switch
        {
            TextLiteral literal => literal.Text,
            TextColorChange color => $"<fontcolor[{color.HexColor}]>",
            FontSizeChange size => $"<fontsize[{(int)(size.Size * 1.3333)}]>",
            VariableReference varRef => $"[v:{varRef.VariableId}]",
            CharacterNameReference charRef => $"<character[{charRef.CharacterId}]>",
            PartyMemberReference partyRef => $"<party[{partyRef.PartyIndex}]>",
            InlineIcon icon => $"<icon[{icon.IconIndex}]>",
            CurrencySymbol => currencyUnit,
            WaitCommand w => $"<wait[{w.Duration.Milliseconds}]>",
            PauseForInput => "<pause>",
            InstantDisplayStart => "<displayall>",
            InstantDisplayEnd => "<\\displayall>",
            AutoContinue => "<continue>",
            _ => null
        };
    }

    /// <summary>
    /// Gets a debug representation of the rich text.
    /// </summary>
    public override string ToString()
    {
        return string.Concat(Segments.Select(s => s.ToString()));
    }
}
