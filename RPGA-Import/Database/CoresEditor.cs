using System.Text;
using MAR.Game.RPGCore;
using MAR.Game.RPGCore.Core;
using MAR.Game.Shared.Extensions;
using RPGA_Import.Common;

namespace RPGA_Import.Database;

/// <summary>
/// Handles editing of the RPGA Cores.json file.
/// Manages RPGCoreParameters updates for resolution and other core settings.
/// Loads existing cores from the JSON, modifies them, and saves back.
/// </summary>
public class CoresEditor
{
    private readonly ILogger _logger;
    private const string CoresFilename = "Cores.json";
    private const string RpgCoreName = "MAR.Game.RPGCore";

    public CoresEditor(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Updates the RPGCore resolution settings in Cores.json.
    /// </summary>
    /// <param name="context">Processing context</param>
    /// <param name="width">Target game resolution width</param>
    /// <param name="height">Target game resolution height</param>
    public void UpdateResolution(ProcessingContext context, int width, int height)
    {
        var coresPath = Path.Combine(context.OutputDirectory, "Content", CoresFilename);

        try
        {
            _logger.LogSection("UPDATING CORE RESOLUTION");

            context.ThrowIfCancellationRequested();

            if (!File.Exists(coresPath))
            {
                _logger.Log($"  Cores.json not found at: {coresPath}");
                _logger.LogSectionEnd();
                return;
            }

            _logger.Log($"  Updating resolution in: {coresPath}");
            _logger.Log($"  Target resolution: {width}x{height}");

            // Load the cores list from JSON
            var json = File.ReadAllText(coresPath);
            var coresList = json.Deserialize<List<CoreEntry>>();

            if (coresList == null || coresList.Count == 0)
            {
                _logger.Log("  No cores found in Cores.json");
                _logger.LogSectionEnd();
                return;
            }

            // Find the RPGCore entry
            var rpgCoreEntry = coresList.FirstOrDefault(e => e.Name == RpgCoreName);
            if (rpgCoreEntry == null)
            {
                _logger.Log($"  {RpgCoreName} not found in Cores.json");
                _logger.LogSectionEnd();
                return;
            }

            // Create an RPGCore instance to handle parameter deserialization/serialization
            var core = new RPGCore();

            // Create parameters and populate from existing JSON
            var parameters = Activator.CreateInstance(core.ParametersType) as RPGCoreParameters;
            if (parameters == null)
            {
                _logger.Log("  Failed to create RPGCoreParameters instance");
                _logger.LogSectionEnd();
                return;
            }

            // Populate parameters from the existing entry
            if (!string.IsNullOrEmpty(rpgCoreEntry.Parameters))
            {
                parameters.Populate(rpgCoreEntry.Parameters);
            }

            // Update resolution
            int previousWidth = parameters.Width;
            int previousHeight = parameters.Height;
            parameters.Width = width;
            parameters.Height = height;

            _logger.Log($"  Changed resolution from {previousWidth}x{previousHeight} to {width}x{height}");

            context.ThrowIfCancellationRequested();

            // Serialize the updated parameters back to the entry
            rpgCoreEntry.Parameters = parameters.Serialize();

            // Save the entire cores list back to JSON
            var updatedJson = coresList.Serialize();
            File.WriteAllText(coresPath, updatedJson, Encoding.UTF8);

            context.State.TrackFile(coresPath);

            _logger.Log("  Cores.json updated successfully");
            _logger.LogSectionEnd();
        }
        catch (OperationCanceledException)
        {
            _logger.Log("\n  Core resolution update cancelled");
            _logger.LogSectionEnd();
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError("  Error updating core resolution", ex);
            _logger.LogSectionEnd();
            throw;
        }
    }

    /// <summary>
    /// DTO for Cores.json entries - matches the structure used by MAR.
    /// </summary>
    private class CoreEntry
    {
        public string Name { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = true;
        public string Parameters { get; set; } = string.Empty;
    }
}
