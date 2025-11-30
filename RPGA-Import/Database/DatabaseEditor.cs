using MAR.Game.RPGCore.Models.Maps;
using RPGA_Import.Common;

namespace RPGA_Import.Database;

/// <summary>
/// Handles editing of the RPGA project Database.json file (tilesets)
/// </summary>
public class DatabaseEditor
{
    private readonly ILogger _logger;

    public DatabaseEditor(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Update the Tileset database with reconstructed tilesets.
    /// Uses partial JSON update to avoid deserialization issues with polymorphic types.
    /// </summary>
    /// <param name="context">Processing context containing shared state and services</param>
    /// <param name="tilesets">The tilesets to replace existing ones with</param>
    public void UpdateTilesets(ProcessingContext context, List<Tileset> tilesets)
    {
        var dbContext = new RPGDatabaseContext(context.OutputDirectory);

        try
        {
            _logger.LogSection("UPDATING DATABASE");

            context.ThrowIfCancellationRequested();

            if (!dbContext.Exists())
            {
                _logger.Log($"  Database.json not found at: {dbContext.DatabasePath}");
                return;
            }

            context.ThrowIfCancellationRequested();

            context.Progress?.ReportProgress(0.1, "Loading database...");
            _logger.Log($"  Updating tilesets in: {dbContext.DatabasePath}");

            // Log the tilesets being added
            _logger.Log($"  Replacing with {tilesets.Count} new tileset(s):");
            foreach (var tileset in tilesets)
            {
                _logger.Log($"    + {tileset.Name}");
            }

            context.ThrowIfCancellationRequested();
            context.Progress?.ReportProgress(0.5, "Updating tilesets...");

            // Use partial update to avoid deserializing the entire database
            // This avoids polymorphic deserialization issues with types like BaseSceneTransition
            int previousCount = dbContext.UpdateTilesetsOnly(tilesets);

            _logger.Log($"  Replaced {previousCount} existing tileset(s) with {tilesets.Count} new tileset(s)");

            context.ThrowIfCancellationRequested();

            context.Progress?.ReportProgress(1.0, "Database saved successfully");
            _logger.Log($"  Database saved successfully to: {dbContext.DatabasePath}");

            _logger.LogSectionEnd();
        }
        catch (OperationCanceledException)
        {
            _logger.Log("\n  Database update cancelled");
            _logger.LogSectionEnd();
            throw; // Re-throw to propagate cancellation
        }
        catch (Exception ex)
        {
            _logger.LogError("  Error updating database", ex);
            _logger.LogSectionEnd();
            throw; // Re-throw unexpected exceptions
        }
    }
}
