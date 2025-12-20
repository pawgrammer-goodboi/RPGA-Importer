using MAR.Game.Shared.Models.UserInterfaces;
using RPGA_Import.Input.Windows;
using RPGA_Import.UniversalModels.Windows;

namespace RPGA_Import.Processors;

/// <summary>
/// Result of user interface processing containing generated UserInterface objects.
/// </summary>
public class UserInterfaceProcessingResult
{
    /// <summary>
    /// Generated RPGA UserInterface objects using actual MAR types.
    /// </summary>
    public List<UserInterface> ReconstructedUserInterfaces { get; init; } = [];

    /// <summary>
    /// Universal window representations (intermediate format).
    /// </summary>
    public List<UniversalWindow> UniversalWindows { get; init; } = [];

    /// <summary>
    /// Window graphics extraction result.
    /// </summary>
    public WindowGraphicsResult? Graphics { get; init; }

    /// <summary>
    /// Color palette for text codes (from windowskin or default).
    /// </summary>
    public string[] TextColorPalette { get; init; } = RmmzWindowConfig.TextColorPalette;

    /// <summary>
    /// Currency unit string from system.json (e.g., "G", "Gold").
    /// </summary>
    public string CurrencyUnit { get; init; } = "G";

    /// <summary>
    /// Number of UserInterfaces generated.
    /// </summary>
    public int Count => ReconstructedUserInterfaces.Count;

    /// <summary>
    /// Whether any UserInterfaces were generated.
    /// </summary>
    public bool HasResults => ReconstructedUserInterfaces.Count > 0;

    /// <summary>
    /// Empty result for when no UIs are processed.
    /// </summary>
    public static UserInterfaceProcessingResult Empty => new();

    /// <summary>
    /// Gets the ID of the Message UserInterface.
    /// </summary>
    /// <returns>The Message UI ID, or Guid.Empty if not found</returns>
    public Guid GetMessageUserInterfaceId()
    {
        var messageWindow = UniversalWindows.FirstOrDefault(w => w.Type == WindowType.Message);
        return messageWindow?.Id ?? Guid.Empty;
    }
}
