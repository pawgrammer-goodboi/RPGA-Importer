using System.Text.Json;
using RPGA_Import.UniversalModels.Commands;

namespace RPGA_Import.Input.Maps;

/// <summary>
/// RMMZ event command codes.
/// </summary>
public static class RpgMakerCommandCodes
{
    /// <summary>
    /// Show Text command - displays a message box.
    /// </summary>
    public const int ShowText = 101;

    /// <summary>
    /// Text Data - continuation line for Show Text.
    /// </summary>
    public const int TextData = 401;

    /// <summary>
    /// End of command list.
    /// </summary>
    public const int End = 0;
}

/// <summary>
/// Parses RMMZ event command lists into universal commands.
/// </summary>
public static class RpgMakerCommandParser
{
    /// <summary>
    /// Parses an event command list into universal commands.
    /// </summary>
    /// <param name="commands">The RMMZ event command list</param>
    /// <returns>List of universal commands</returns>
    public static List<UniversalCommand> Parse(List<RpgMakerEventCommand>? commands)
    {
        var result = new List<UniversalCommand>();

        if (commands == null || commands.Count == 0)
            return result;

        int index = 0;
        while (index < commands.Count)
        {
            var cmd = commands[index];

            switch (cmd.Code)
            {
                case RpgMakerCommandCodes.ShowText:
                    var messageCmd = ParseShowText(commands, ref index);
                    if (messageCmd != null)
                        result.Add(messageCmd);
                    break;

                case RpgMakerCommandCodes.End:
                    // End of command list
                    index++;
                    break;

                default:
                    // Skip unhandled commands for now
                    index++;
                    break;
            }
        }

        return result;
    }

    /// <summary>
    /// Parses a Show Text command (101) and its text lines (401).
    /// </summary>
    private static UniversalMessageBoxCommand? ParseShowText(
        List<RpgMakerEventCommand> commands,
        ref int index)
    {
        var cmd = commands[index];

        if (cmd.Parameters == null || cmd.Parameters.Count < 5)
        {
            index++;
            return null;
        }

        var messageCmd = new UniversalMessageBoxCommand
        {
            FaceImageName = GetStringParam(cmd.Parameters, 0, ""),
            FaceImageIndex = GetIntParam(cmd.Parameters, 1, 0),
            BackgroundType = (MessageBackgroundType)GetIntParam(cmd.Parameters, 2, 0),
            Position = (MessagePosition)GetIntParam(cmd.Parameters, 3, 2),
            SpeakerName = GetStringParam(cmd.Parameters, 4, "")
        };

        // Move past the 101 command
        index++;

        // Collect all 401 text lines that follow
        while (index < commands.Count && commands[index].Code == RpgMakerCommandCodes.TextData)
        {
            var textCmd = commands[index];
            if (textCmd.Parameters != null && textCmd.Parameters.Count > 0)
            {
                string textLine = GetStringParam(textCmd.Parameters, 0, "");
                messageCmd.TextLines.Add(textLine);
            }
            index++;
        }

        return messageCmd;
    }

    /// <summary>
    /// Gets a string parameter from the parameter list.
    /// </summary>
    private static string GetStringParam(List<JsonElement> parameters, int index, string defaultValue)
    {
        if (index >= parameters.Count)
            return defaultValue;

        var element = parameters[index];
        return element.ValueKind == JsonValueKind.String
            ? element.GetString() ?? defaultValue
            : defaultValue;
    }

    /// <summary>
    /// Gets an integer parameter from the parameter list.
    /// </summary>
    private static int GetIntParam(List<JsonElement> parameters, int index, int defaultValue)
    {
        if (index >= parameters.Count)
            return defaultValue;

        var element = parameters[index];
        return element.ValueKind == JsonValueKind.Number
            ? element.GetInt32()
            : defaultValue;
    }
}
