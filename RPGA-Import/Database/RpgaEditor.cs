using MAR.Game.RPGCore.Models.Maps;
using MAR.Game.Shared.Agents;
using MAR.Game.Shared.Extensions;
using RPGA_Import.Common;
using RPGA_Import.Input.Maps;
using RPGA_Import.Processors;

namespace RPGA_Import.Database;

/// <summary>
/// Unified editor for RPGA project files.
/// Delegates to DatabaseEditor for Database.json and ProjectEditor for RPG.project and maps.
/// </summary>
public class RpgaEditor
{
    private static bool _jsonTypesInitialized;

    private readonly DatabaseEditor _databaseEditor;
    private readonly ProjectEditor _projectEditor;

    public RpgaEditor(DatabaseEditor databaseEditor, ProjectEditor projectEditor)
    {
        _databaseEditor = databaseEditor;
        _projectEditor = projectEditor;

        // Initialize RPGA JSON type registry for polymorphic serialization
        InitializeJsonTypes();
    }

    /// <summary>
    /// Initializes the RPGA JSON type registry for polymorphic serialization.
    /// This ensures all Command subclasses (like PlayBackgroundEffectCommand) are
    /// properly registered before any serialization occurs.
    /// </summary>
    /// <remarks>
    /// RPGA's JsonExtensions.PrepareTypes() scans GameAgent.Assemblies for types with
    /// [JsonTypeRegistry] attributes. Since we're running outside the full RPG Architect
    /// runtime, we need to set GameAgent.Assemblies ourselves before calling PrepareTypes().
    /// </remarks>
    private static void InitializeJsonTypes()
    {
        if (_jsonTypesInitialized)
            return;

        // Auto-discover all loaded MAR assemblies that may contain [JsonTypeRegistry] types
        GameAgent.Assemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(a => a.FullName?.StartsWith("MAR.Game.") == true)
            .ToArray();

        // Now PrepareTypes() will scan our assemblies and register all types
        // that have [JsonTypeRegistry] attributes
        JsonExtensions.PrepareTypes();

        _jsonTypesInitialized = true;
    }

    /// <summary>
    /// Updates the tileset database with reconstructed tilesets.
    /// </summary>
    /// <param name="context">Processing context</param>
    /// <param name="tilesets">The tilesets to add</param>
    public void UpdateTilesets(ProcessingContext context, List<Tileset> tilesets)
    {
        _databaseEditor.UpdateTilesets(context, tilesets);
    }

    /// <summary>
    /// Updates the project with processed maps.
    /// Saves map files and updates the map hierarchy in RPG.project.
    /// </summary>
    /// <param name="context">Processing context</param>
    /// <param name="mapResults">Results from map processing</param>
    /// <param name="mapInfos">Map hierarchy info from RPG Maker</param>
    /// <param name="tilesetResults">Tileset processing results (for shadow slot info)</param>
    public void UpdateMaps(
        ProcessingContext context,
        AllMapsProcessingResult mapResults,
        List<RpgMakerMapInfo?> mapInfos,
        List<TilesetProcessingResult> tilesetResults)
    {
        // Build shadow slot index mapping from tileset results
        var shadowSlotIndices = new Dictionary<int, int>();
        for (int i = 0; i < tilesetResults.Count; i++)
        {
            var shadowSlot = tilesetResults[i].ShadowSlotIndex;
            if (shadowSlot.HasValue)
            {
                shadowSlotIndices[i] = shadowSlot.Value;
            }
        }

        _projectEditor.UpdateMaps(context, mapResults, mapInfos, shadowSlotIndices);
    }
}
