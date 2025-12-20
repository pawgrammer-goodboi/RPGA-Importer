using MAR.Game.RPGCore.Models.Maps;
using MAR.Game.Shared.Models.Natives;
using MAR.Game.Shared.Models.UserInterfaces;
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

    /// <summary>
    /// Update the UserInterface database with generated UserInterfaces.
    /// Uses partial JSON update to avoid deserialization issues with polymorphic types.
    /// </summary>
    /// <param name="context">Processing context containing shared state and services</param>
    /// <param name="userInterfaces">The UserInterface objects to add (using actual MAR types)</param>
    public void UpdateUserInterfaces(ProcessingContext context, List<UserInterface> userInterfaces)
    {
        var dbContext = new RPGDatabaseContext(context.OutputDirectory);

        try
        {
            _logger.LogSection("UPDATING USERINTERFACES");

            context.ThrowIfCancellationRequested();

            if (!dbContext.Exists())
            {
                _logger.Log($"  Database.json not found at: {dbContext.DatabasePath}");
                return;
            }

            context.ThrowIfCancellationRequested();

            context.Progress?.ReportProgress(0.1, "Loading database...");
            _logger.Log($"  Updating UserInterfaces in: {dbContext.DatabasePath}");

            // Log the UserInterfaces being added
            _logger.Log($"  Replacing with {userInterfaces.Count} new UserInterface(s):");
            foreach (var ui in userInterfaces)
            {
                _logger.Log($"    + {ui.Name}");
            }

            context.ThrowIfCancellationRequested();
            context.Progress?.ReportProgress(0.5, "Updating UserInterfaces...");

            // Use partial update to avoid deserializing the entire database
            int previousCount = dbContext.UpdateUserInterfacesOnly(userInterfaces);

            _logger.Log($"  Replaced {previousCount} existing UserInterface(s) with {userInterfaces.Count} new UserInterface(s)");

            context.ThrowIfCancellationRequested();

            context.Progress?.ReportProgress(1.0, "Database saved successfully");
            _logger.Log($"  Database saved successfully to: {dbContext.DatabasePath}");

            _logger.LogSectionEnd();
        }
        catch (OperationCanceledException)
        {
            _logger.Log("\n  UserInterface update cancelled");
            _logger.LogSectionEnd();
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError("  Error updating UserInterfaces", ex);
            _logger.LogSectionEnd();
            throw;
        }
    }

    /// <summary>
    /// Update the FontFamilies database with reconstructed font families.
    /// Uses partial JSON update to avoid deserialization issues with polymorphic types.
    /// </summary>
    /// <param name="context">Processing context containing shared state and services</param>
    /// <param name="fontFamilies">The FontFamily objects to replace existing ones with</param>
    public void UpdateFontFamilies(ProcessingContext context, List<FontFamily> fontFamilies)
    {
        var dbContext = new RPGDatabaseContext(context.OutputDirectory);

        try
        {
            _logger.LogSection("UPDATING FONTFAMILIES");

            context.ThrowIfCancellationRequested();

            if (!dbContext.Exists())
            {
                _logger.Log($"  Database.json not found at: {dbContext.DatabasePath}");
                return;
            }

            context.ThrowIfCancellationRequested();

            context.Progress?.ReportProgress(0.1, "Loading database...");
            _logger.Log($"  Updating FontFamilies in: {dbContext.DatabasePath}");

            // Log the FontFamilies being added
            _logger.Log($"  Replacing with {fontFamilies.Count} new FontFamily/families:");
            foreach (var font in fontFamilies)
            {
                _logger.Log($"    + {font.Name} (Normal: {font.Normal})");
            }

            context.ThrowIfCancellationRequested();
            context.Progress?.ReportProgress(0.5, "Updating FontFamilies...");

            // Use partial update to avoid deserializing the entire database
            int previousCount = dbContext.UpdateFontFamiliesOnly(fontFamilies);

            _logger.Log($"  Replaced {previousCount} existing FontFamily/families with {fontFamilies.Count} new FontFamily/families");

            context.ThrowIfCancellationRequested();

            context.Progress?.ReportProgress(1.0, "Database saved successfully");
            _logger.Log($"  Database saved successfully to: {dbContext.DatabasePath}");

            _logger.LogSectionEnd();
        }
        catch (OperationCanceledException)
        {
            _logger.Log("\n  FontFamilies update cancelled");
            _logger.LogSectionEnd();
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError("  Error updating FontFamilies", ex);
            _logger.LogSectionEnd();
            throw;
        }
    }
}
