using System.Text.RegularExpressions;
using RPGA_Import.UniversalModels.Text;

namespace RPGA_Import.Input.Windows;

/// <summary>
/// Parses RMMZ text escape codes into universal format.
///
/// RMMZ uses backslash codes: \V[n], \N[n], \C[n], etc.
/// These are parsed into UniversalTextSegment instances for format-agnostic processing.
/// </summary>
public partial class TextCodeConverter
{
    // Master pattern that matches all RMMZ escape codes
    // Order matters - longer/more specific patterns should be tried first
    [GeneratedRegex(@"\\V\[(\d+)\]|\\N\[(\d+)\]|\\P\[(\d+)\]|\\C\[(\d+)\]|\\I\[(\d+)\]|\\FS\[(\d+)\]|\\PX\[(\d+)\]|\\PY\[(\d+)\]|\\\{|\\\}|\\G|\\\.|\\\||\\!|\\>|\\<|\\\^", RegexOptions.IgnoreCase)]
    private static partial Regex AllEscapeCodesPattern();

    /// <summary>
    /// Parses RMMZ text with escape codes into universal rich text format.
    /// </summary>
    /// <param name="rmmzText">Text with RMMZ escape codes.</param>
    /// <param name="colorPalette">Color palette for \C[n] conversion (hex strings).</param>
    /// <returns>Universal rich text representation.</returns>
    public UniversalRichText ParseToUniversal(string rmmzText, string[] colorPalette)
    {
        if (string.IsNullOrEmpty(rmmzText))
            return UniversalRichText.Empty;

        var segments = new List<UniversalTextSegment>();
        var pattern = AllEscapeCodesPattern();
        var lastIndex = 0;

        foreach (Match match in pattern.Matches(rmmzText))
        {
            // Add any literal text before this match
            if (match.Index > lastIndex)
            {
                var literalText = rmmzText.Substring(lastIndex, match.Index - lastIndex);
                segments.Add(new TextLiteral { Text = literalText });
            }

            // Parse the escape code into a segment
            var segment = ParseEscapeCode(match, colorPalette);
            if (segment != null)
            {
                segments.Add(segment);
            }

            lastIndex = match.Index + match.Length;
        }

        // Add any remaining literal text
        if (lastIndex < rmmzText.Length)
        {
            var literalText = rmmzText.Substring(lastIndex);
            segments.Add(new TextLiteral { Text = literalText });
        }

        return new UniversalRichText { Segments = segments };
    }

    /// <summary>
    /// Parses a single escape code match into a universal segment.
    /// </summary>
    private UniversalTextSegment? ParseEscapeCode(Match match, string[] colorPalette)
    {
        var code = match.Value.ToUpperInvariant();

        // Variable: \V[n]
        if (match.Groups[1].Success)
        {
            return new VariableReference { VariableId = int.Parse(match.Groups[1].Value) };
        }

        // Actor name: \N[n]
        if (match.Groups[2].Success)
        {
            return new CharacterNameReference { CharacterId = int.Parse(match.Groups[2].Value) };
        }

        // Party member: \P[n] - RMMZ is 1-indexed
        if (match.Groups[3].Success)
        {
            var index = int.Parse(match.Groups[3].Value);
            return new PartyMemberReference { PartyIndex = Math.Max(0, index - 1) };
        }

        // Color: \C[n]
        if (match.Groups[4].Success)
        {
            var index = int.Parse(match.Groups[4].Value);
            var hex = index >= 0 && index < colorPalette.Length
                ? colorPalette[index]
                : "#ffffff";
            return new TextColorChange { HexColor = hex };
        }

        // Icon: \I[n]
        if (match.Groups[5].Success)
        {
            return new InlineIcon { IconIndex = int.Parse(match.Groups[5].Value) };
        }

        // Font size: \FS[n]
        if (match.Groups[6].Success)
        {
            return new FontSizeChange { Size = int.Parse(match.Groups[6].Value) };
        }

        // Position X/Y: \PX[n], \PY[n] - No universal equivalent, ignore
        if (match.Groups[7].Success || match.Groups[8].Success)
        {
            return null;
        }

        // Simple codes
        return code switch
        {
            @"\G" => new CurrencySymbol(),
            @"\." => new WaitCommand { Duration = TimeSpan.FromMilliseconds(250) },
            @"\|" => new WaitCommand { Duration = TimeSpan.FromMilliseconds(1000) },
            @"\!" => new PauseForInput(),
            @"\>" => new InstantDisplayStart(),
            @"\<" => new InstantDisplayEnd(),
            @"\^" => new AutoContinue(),
            @"\{" => new FontSizeChange { Size = 38 }, // RMMZ increases by 12 from default 26
            @"\}" => new FontSizeChange { Size = 24 }, // RMMZ decreases by 12
            _ => null
        };
    }

    /// <summary>
    /// Checks if text contains any RMMZ escape codes.
    /// </summary>
    public bool HasEscapeCodes(string text)
    {
        if (string.IsNullOrEmpty(text))
            return false;

        return text.Contains('\\') && AllEscapeCodesPattern().IsMatch(text);
    }

    /// <summary>
    /// Strips all escape codes from text, returning plain text.
    /// </summary>
    public string StripEscapeCodes(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        return AllEscapeCodesPattern().Replace(text, "");
    }
}
