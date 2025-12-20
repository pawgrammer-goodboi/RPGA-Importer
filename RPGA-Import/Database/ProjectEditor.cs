using System.Collections.ObjectModel;
using System.Text;
using MAR.Game.Editors.RPG.Models;
using MAR.Game.RPGCore.Models.Maps;
using MAR.Game.Shared.Extensions;
using RPGA_Import.Common;
using RPGA_Import.Input.Maps;
using RPGA_Import.Output.Maps;
using RPGA_Import.Processors;

namespace RPGA_Import.Database;

/// <summary>
/// Handles editing of the RPGA project file (RPG.project) and map files.
/// Manages MapHierarchy updates and map file saving.
/// </summary>
public class ProjectEditor
{
    private readonly ILogger _logger;
    private readonly MapReconstructor _mapReconstructor;
    private const string ProjectFilename = "RPG.project";

    public ProjectEditor(ILogger logger, MapReconstructor mapReconstructor)
    {
        _logger = logger;
        _mapReconstructor = mapReconstructor;
    }

    /// <summary>
    /// Updates the project with all processed maps.
    /// Saves map files and updates the map hierarchy in the project file.
    /// </summary>
    /// <param name="context">Processing context</param>
    /// <param name="mapResults">Results from map processing</param>
    /// <param name="mapInfos">Map hierarchy info from RPG Maker</param>
    /// <param name="shadowSlotIndices">Shadow slot index per output tileset index (optional)</param>
    /// <param name="messageUserInterfaceId">The ID of the Message UserInterface for message commands</param>
    /// <param name="textColorPalette">Color palette for text code conversion</param>
    /// <param name="currencyUnit">Currency unit string for text code conversion</param>
    public void UpdateMaps(ProcessingContext context, AllMapsProcessingResult mapResults, List<RpgMakerMapInfo?> mapInfos, Dictionary<int, int>? shadowSlotIndices = null, Guid messageUserInterfaceId = default, string[]? textColorPalette = null, string? currencyUnit = null)
    {

        try
        {
            _logger.LogSection("UPDATING PROJECT WITH MAPS");

            if (mapResults.Maps.Count == 0)
            {
                _logger.Log("No maps to save.");
                _logger.LogSectionEnd();
                return;
            }

            // Load the project file
            string projectPath = Path.Combine(context.OutputDirectory, ProjectFilename);
            if (!File.Exists(projectPath))
            {
                throw new FileNotFoundException($"Project file not found: {projectPath}");
            }

            _logger.Log($"Loading project from: {projectPath}");
            var project = LoadProject(projectPath);

            context.ThrowIfCancellationRequested();

            // Ensure Maps directory exists
            string mapsDirectory = Path.Combine(context.OutputDirectory, "Content", "Maps");
            if (!Directory.Exists(mapsDirectory))
            {
                Directory.CreateDirectory(mapsDirectory);
                _logger.Log($"Created Maps directory: {mapsDirectory}");
            }

            // Save map files and collect Map objects
            _logger.Log($"Saving {mapResults.Maps.Count} map file(s):");
            var savedMaps = new Dictionary<int, Map>();

            foreach (var (mapId, mapResult) in mapResults.Maps.OrderBy(kvp => kvp.Key))
            {
                context.ThrowIfCancellationRequested();

                // Determine shadow slot index for this map's tileset
                int? shadowSlotIndex = null;
                if (shadowSlotIndices != null &&
                    mapResults.TilesetIdToOutputIndex.TryGetValue(mapResult.SourceTilesetId, out var outputTilesetIndex) &&
                    shadowSlotIndices.TryGetValue(outputTilesetIndex, out var slotIndex))
                {
                    shadowSlotIndex = slotIndex;
                }

                // Reconstruct the RPGA map
                var rpgaMap = _mapReconstructor.ReconstructMap(
                    mapResult.UniversalMap,
                    mapResults.TilesetIdToOutputIndex,
                    shadowSlotIndex,
                    messageUserInterfaceId,
                    mapResults.PortraitResults,
                    textColorPalette,
                    currencyUnit);

                // Save the map file
                SaveMapFile(context, rpgaMap, mapId);
                savedMaps[mapId] = rpgaMap;
            }

            _logger.Log($"\nSuccessfully saved {savedMaps.Count} map file(s).");

            context.ThrowIfCancellationRequested();

            // Build and update map hierarchy
            _logger.Log("\nUpdating map hierarchy...");
            var mapHierarchy = BuildMapHierarchy(mapInfos, savedMaps);

            // Update project with new map hierarchies
            project.MapHierarchies.Clear();
            foreach (var hierarchy in mapHierarchy)
            {
                project.MapHierarchies.Add(hierarchy);
            }

            _logger.Log($"Set {mapHierarchy.Count} root map(s) in hierarchy.");

            context.ThrowIfCancellationRequested();

            // Update RenderParallaxLayers setting if any map has a visible parallax
            if (mapResults.HasVisibleParallax)
            {
                project.Settings ??= new Dictionary<string, string>();
                project.Settings["RenderParallaxLayers"] = "true";
                _logger.Log("Enabled RenderParallaxLayers setting.");
            }

            // Save the project file
            _logger.Log($"\nSaving project to: {projectPath}");
            SaveProject(project, projectPath);

            context.State.TrackFile(projectPath);

            _logger.Log("Project saved successfully.");
            _logger.LogSectionEnd();
        }
        catch (OperationCanceledException)
        {
            _logger.Log("\n  Project update cancelled");
            _logger.LogSectionEnd();
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError("  Error updating project", ex);
            _logger.LogSectionEnd();
            throw;
        }
    }

    /// <summary>
    /// Loads the project file as an RPGProjectContext.
    /// </summary>
    private RPGProjectContext LoadProject(string projectPath)
    {
        string json = File.ReadAllText(projectPath, Encoding.UTF8);
        var project = json.Deserialize<RPGProjectContext>();

        if (project == null)
        {
            throw new InvalidOperationException($"Failed to deserialize project file: {projectPath}");
        }

        // Ensure MapHierarchies is initialized
        project.MapHierarchies ??= new ObservableCollection<MapHierarchy>();

        return project;
    }

    /// <summary>
    /// Saves the project file.
    /// </summary>
    private void SaveProject(RPGProjectContext project, string projectPath)
    {
        string json = project.Serialize();
        File.WriteAllText(projectPath, json, Encoding.UTF8);
    }

    /// <summary>
    /// Saves a single map file to the output directory.
    /// </summary>
    private void SaveMapFile(ProcessingContext context, Map map, int mapId)
    {
        var logger = context.Logger;

        string outputPath = Path.Combine(
            context.OutputDirectory,
            "Content",
            "Maps",
            Map.Filename(mapId)
        );

        string json = map.Serialize();
        File.WriteAllText(outputPath, json, Encoding.UTF8);

        context.State.TrackFile(outputPath);

        _logger.Log($"  Saved: {Map.Filename(mapId)} ({map.Width}x{map.Height}, tileset {map.TilesetIndex})");
    }

    /// <summary>
    /// Builds the map hierarchy from RPG Maker MapInfos.
    /// </summary>
    private List<MapHierarchy> BuildMapHierarchy(
        List<RpgMakerMapInfo?> mapInfos,
        Dictionary<int, Map> savedMaps)
    {
        // Filter out null entries and create lookup
        var validInfos = mapInfos
            .Where(info => info != null && info.Id > 0)
            .Cast<RpgMakerMapInfo>()
            .ToDictionary(info => info.Id);

        // Create MapHierarchy objects for each saved map
        var hierarchyLookup = new Dictionary<int, MapHierarchy>();

        foreach (var (mapId, map) in savedMaps)
        {
            var hierarchy = new MapHierarchy
            {
                ID = mapId,
                Name = validInfos.TryGetValue(mapId, out var info) ? info.Name : $"Map {mapId}",
                IsExpanded = validInfos.TryGetValue(mapId, out var expandInfo) && expandInfo.Expanded,
                Children = new ObservableCollection<MapHierarchy>()
            };

            hierarchyLookup[mapId] = hierarchy;
        }

        // Build tree structure based on parent relationships
        var rootMaps = new List<MapHierarchy>();

        foreach (var (mapId, hierarchy) in hierarchyLookup)
        {
            if (!validInfos.TryGetValue(mapId, out var info))
            {
                // No info, add as root
                rootMaps.Add(hierarchy);
                continue;
            }

            int parentId = info.ParentId;

            if (parentId == 0 || !hierarchyLookup.ContainsKey(parentId))
            {
                // Root level map (parentId 0) or parent not in our set
                rootMaps.Add(hierarchy);
            }
            else
            {
                // Add as child of parent
                hierarchyLookup[parentId].Children.Add(hierarchy);
            }
        }

        // Sort root maps by order
        rootMaps = rootMaps
            .OrderBy(h => validInfos.TryGetValue(h.ID, out var info) ? info.Order : int.MaxValue)
            .ToList();

        // Sort children recursively
        SortChildrenRecursively(rootMaps, validInfos);

        _logger.Log($"  Built hierarchy: {rootMaps.Count} root map(s), {hierarchyLookup.Count} total maps");

        return rootMaps;
    }

    /// <summary>
    /// Recursively sorts children by their order property.
    /// </summary>
    private void SortChildrenRecursively(List<MapHierarchy> hierarchies, Dictionary<int, RpgMakerMapInfo> infos)
    {
        foreach (var hierarchy in hierarchies)
        {
            if (hierarchy.Children.Count > 0)
            {
                var sortedChildren = hierarchy.Children
                    .OrderBy(h => infos.TryGetValue(h.ID, out var info) ? info.Order : int.MaxValue)
                    .ToList();

                hierarchy.Children.Clear();
                foreach (var child in sortedChildren)
                {
                    hierarchy.Children.Add(child);
                }

                SortChildrenRecursively(sortedChildren, infos);
            }
        }
    }
}
