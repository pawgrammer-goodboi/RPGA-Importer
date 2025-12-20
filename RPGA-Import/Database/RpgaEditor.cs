using MAR.Game.RPGCore.Models.Maps;
using MAR.Game.Shared.Agents;
using MAR.Game.Shared.Extensions;
using MAR.Game.Shared.Models.Natives;
using MAR.Game.Shared.Models.UserInterfaces;
using RPGA_Import.Common;
using RPGA_Import.Input.Maps;
using RPGA_Import.Processors;

namespace RPGA_Import.Database;

/// <summary>
/// Unified editor for RPGA project files.
/// Delegates to DatabaseEditor for Database.json, ProjectEditor for RPG.project and maps,
/// and CoresEditor for Cores.json.
/// </summary>
public class RpgaEditor
{
    private static bool _jsonTypesInitialized;

    private readonly DatabaseEditor _databaseEditor;
    private readonly ProjectEditor _projectEditor;
    private readonly CoresEditor _coresEditor;

    public RpgaEditor(DatabaseEditor databaseEditor, ProjectEditor projectEditor, CoresEditor coresEditor)
    {
        _databaseEditor = databaseEditor;
        _projectEditor = projectEditor;
        _coresEditor = coresEditor;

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

        // Load all MAR.Game assemblies referenced by this assembly and set them in GameAgent
        // PrepareTypes() scans GameAgent.Assemblies for [JsonTypeRegistry] attributes
        GameAgent.Assemblies = typeof(RpgaEditor).Assembly.GetReferencedAssemblies()
            .Where(a => a.FullName?.StartsWith("MAR.Game.") == true)
            .Select(name =>
            {
                try { return System.Reflection.Assembly.Load(name); }
                catch { return null; }
            })
            .Where(a => a != null)
            .ToArray()!;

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
    /// Updates the UserInterface database with generated UserInterfaces.
    /// </summary>
    /// <param name="context">Processing context</param>
    /// <param name="userInterfaces">The UserInterface objects to add (using actual MAR types)</param>
    public void UpdateUserInterfaces(ProcessingContext context, List<UserInterface> userInterfaces)
    {
        _databaseEditor.UpdateUserInterfaces(context, userInterfaces);
    }

    /// <summary>
    /// Updates the RPGCore resolution settings in Cores.json.
    /// </summary>
    /// <param name="context">Processing context</param>
    /// <param name="width">Target game resolution width</param>
    /// <param name="height">Target game resolution height</param>
    public void UpdateResolution(ProcessingContext context, int width, int height)
    {
        _coresEditor.UpdateResolution(context, width, height);
    }

    /// <summary>
    /// Updates the project with processed maps.
    /// Saves map files and updates the map hierarchy in RPG.project.
    /// </summary>
    /// <param name="context">Processing context</param>
    /// <param name="mapResults">Results from map processing</param>
    /// <param name="mapInfos">Map hierarchy info from RPG Maker</param>
    /// <param name="tilesetResults">Tileset processing results (for shadow slot info)</param>
    /// <param name="uiResults">UserInterface processing results (for message UI ID)</param>
    public void UpdateMaps(
        ProcessingContext context,
        AllMapsProcessingResult mapResults,
        List<RpgMakerMapInfo?> mapInfos,
        List<TilesetProcessingResult> tilesetResults,
        UserInterfaceProcessingResult? uiResults = null)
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

        // Get message UI ID for entity commands
        Guid messageUserInterfaceId = uiResults?.GetMessageUserInterfaceId() ?? Guid.Empty;

        // Get text color palette for text code conversion
        string[] textColorPalette = uiResults?.TextColorPalette ?? [];

        // Get currency unit for text code conversion
        string currencyUnit = uiResults?.CurrencyUnit ?? "G";

        _projectEditor.UpdateMaps(context, mapResults, mapInfos, shadowSlotIndices, messageUserInterfaceId, textColorPalette, currencyUnit);
    }

    /// <summary>
    /// Updates the FontFamilies database with processed fonts.
    /// </summary>
    /// <param name="context">Processing context</param>
    /// <param name="fontFamilies">The FontFamily objects to add</param>
    public void UpdateFonts(ProcessingContext context, List<FontFamily> fontFamilies)
    {
        _databaseEditor.UpdateFontFamilies(context, fontFamilies);
    }
}
