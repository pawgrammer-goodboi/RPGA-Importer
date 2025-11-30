using MAR.Game.RPGCore.Models.Maps;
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
    private readonly DatabaseEditor _databaseEditor;
    private readonly ProjectEditor _projectEditor;

    public RpgaEditor(DatabaseEditor databaseEditor, ProjectEditor projectEditor)
    {
        _databaseEditor = databaseEditor;
        _projectEditor = projectEditor;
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
    public void UpdateMaps(ProcessingContext context, AllMapsProcessingResult mapResults, List<RpgMakerMapInfo?> mapInfos)
    {
        _projectEditor.UpdateMaps(context, mapResults, mapInfos);
    }
}
