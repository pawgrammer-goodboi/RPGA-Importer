using MAR.Game.RPGCore.Models.Maps;
using RPGA_Import.UI;

namespace RPGA_Import.Database;

/// <summary>
/// Handles editing of the RPGA project Database.json file
/// </summary>
public class DatabaseEditor
{
    public DatabaseEditor()
    {
    }

    private void Log(string message, Action<string>? logger)
    {
        Console.WriteLine(message);
        logger?.Invoke(message);
    }

    /// <summary>
    /// Update the Tileset database with reconstructed tilesets
    /// </summary>
    /// <param name="projectDirectory">The RPGA project directory</param>
    /// <param name="tilesets">The tilesets to add</param>
    /// <param name="append">If true, append to existing tilesets. If false, replace all tilesets.</param>
    /// <param name="cancellationToken">Cancellation token for async cancellation</param>
    /// <param name="progressReporter">Optional progress reporter</param>
    /// <param name="logger">Optional logger</param>
    public void UpdateTilesets(
        string projectDirectory,
        List<Tileset> tilesets,
        bool append,
        CancellationToken cancellationToken = default,
        ProgressReporter? progressReporter = null,
        Action<string>? logger = null)
    {
        var context = new RPGDatabaseContext(projectDirectory);

        try
        {
            Log("\n" + new string('=', 60), logger);
            Log("UPDATING DATABASE", logger);
            Log(new string('=', 60), logger);

            cancellationToken.ThrowIfCancellationRequested();

            if (!context.Exists())
            {
                Log($"  ✗ Database.json not found at: {context.DatabasePath}", logger);
                return;
            }

            cancellationToken.ThrowIfCancellationRequested();

            // Load database using context
            progressReporter?.ReportProgress(0.1, "Loading database...");
            Log($"  Loading database from: {context.DatabasePath}", logger);

            var database = context.Load();

            cancellationToken.ThrowIfCancellationRequested();

            if (database == null)
            {
                Log($"  ✗ Failed to load database", logger);
                return;
            }

            Log($"  ✓ Database loaded successfully", logger);

            // Update Tileset database
            if (database.Tilesets == null)
            {
                Log($"  ✗ Tilesets database is null in Database.json", logger);
                return;
            }

            if (database.Tilesets.Items == null)
            {
                Log($"  ✗ Tilesets.Items collection is null in Database.json", logger);
                return;
            }

            Log($"  Current tilesets in database: {database.Tilesets.Items.Count}", logger);

            cancellationToken.ThrowIfCancellationRequested();

            // Clear existing tilesets if not appending
            if (!append)
            {
                Log($"  Clearing all existing tilesets...", logger);
                database.Tilesets.Items.Clear();
                Log($"  ✓ All existing tilesets removed", logger);
            }

            Log($"  Adding {tilesets.Count} new tileset(s):", logger);

            progressReporter?.ReportProgress(0.3, "Adding tilesets to database...");

            for (int i = 0; i < tilesets.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var tileset = tilesets[i];

                // Add tileset to database
                database.Tilesets.Items.Add(tileset);
                Log($"    + {tileset.Name}", logger);

                // Report progress
                double addProgress = 0.3 + (0.4 * (i + 1) / tilesets.Count);
                progressReporter?.ReportProgress(addProgress, $"Added {tileset.Name}");
            }

            Log($"  Total tilesets in database: {database.Tilesets.Items.Count}", logger);

            cancellationToken.ThrowIfCancellationRequested();

            // Save database using context
            progressReporter?.ReportProgress(0.8, "Saving database...");
            context.Save(database);

            cancellationToken.ThrowIfCancellationRequested();

            progressReporter?.ReportProgress(1.0, "Database saved successfully");
            Log($"  ✓ Database saved successfully to: {context.DatabasePath}", logger);

            Log(new string('=', 60), logger);
        }
        catch (OperationCanceledException)
        {
            Log("\n  ⚠ Database update cancelled", logger);
            Log(new string('=', 60), logger);
            throw; // Re-throw to propagate cancellation
        }
        catch (Exception ex)
        {
            Log($"  ✗ Error updating database: {ex.Message}", logger);
            Log($"     {ex.StackTrace}", logger);
            Log(new string('=', 60), logger);
            throw; // Re-throw unexpected exceptions
        }
    }
}
