using RPGA_Import.Common;
using RPGA_Import.Input.Maps;
using RPGA_Import.UniversalModels;
using RPGA_Import.UniversalModels.Entities;
using RPGA_Import.UniversalModels.Maps;

namespace RPGA_Import.Processors;

/// <summary>
/// Processes RPG Maker MZ maps into universal map format.
/// Requires tileset processing to be completed first (for tile ID dictionary).
/// </summary>
public class MapProcessor
{
    private readonly ILogger _logger;
    private readonly MapDataLoader _mapDataLoader;

    public MapProcessor(ILogger logger, MapDataLoader mapDataLoader)
    {
        _logger = logger;
        _mapDataLoader = mapDataLoader;
    }

    /// <summary>
    /// Process all maps from the input directory.
    /// </summary>
    /// <param name="config">Processing configuration</param>
    /// <param name="services">Processing services (logger, progress, etc.)</param>
    /// <param name="tilesetResults">Results from tileset processing (for tile ID dictionaries)</param>
    /// <param name="audioResult">Results from audio processing (for audio file paths)</param>
    /// <param name="parallaxResult">Results from parallax processing (for parallax file paths and dimensions)</param>
    /// <param name="characterResult">Results from character processing (for sprite paths)</param>
    /// <param name="portraitResult">Results from portrait processing (for face image paths)</param>
    /// <returns>All processed maps</returns>
    public AllMapsProcessingResult ProcessMaps(
        ProcessingConfig config,
        ProcessingServices services,
        List<TilesetProcessingResult> tilesetResults,
        AudioProcessingResult? audioResult = null,
        ParallaxProcessingResult? parallaxResult = null,
        CharacterProcessingResult? characterResult = null,
        PortraitProcessingResult? portraitResult = null)
    {
        var result = new AllMapsProcessingResult();

        try
        {
            _logger.LogSection("MAP PROCESSOR - Starting map processing");

            // Build a lookup of tileset ID -> tile ID dictionary
            var tilesetDictionaries = BuildTilesetDictionaryLookup(tilesetResults);

            if (tilesetDictionaries.Count == 0)
            {
                _logger.Log("Warning: No tileset dictionaries available. Cannot process maps.");
                return result;
            }

            // Build mapping from source tileset IDs to output indices
            // Empty tilesets are skipped, so we need to compact the indices
            result.TilesetIdToOutputIndex = BuildTilesetIdMapping(tilesetResults);

            // Store portrait results for use during reconstruction
            result.PortraitResults = portraitResult;

            services.ThrowIfCancellationRequested();

            // Load map infos for names and hierarchy (load once, convert to dictionary)
            var mapInfosList = _mapDataLoader.LoadMapInfosList(config.InputDirectory);
            var mapInfos = MapDataLoader.MapInfosListToDictionary(mapInfosList);
            _logger.Log($"Loaded {mapInfos.Count} map info entries");

            // Store map infos in result for hierarchy building later
            result.MapInfos = mapInfosList;

            // Get list of map files
            var mapFiles = _mapDataLoader.GetMapFilePaths(config.InputDirectory);
            _logger.Log($"Found {mapFiles.Count} map file(s) to process");

            if (mapFiles.Count == 0)
            {
                _logger.Log("No maps found to process.");
                return result;
            }

            services.ThrowIfCancellationRequested();

            // Process each map
            int processedCount = 0;
            int errorCount = 0;

            foreach (var (mapId, filePath) in mapFiles)
            {
                services.ThrowIfCancellationRequested();

                // Report progress
                double progress = (double)processedCount / mapFiles.Count;
                services.Progress?.ReportProgress(progress, $"Processing map {mapId}");

                try
                {
                    var mapResult = ProcessSingleMap(
                        mapId,
                        filePath,
                        mapInfos,
                        tilesetDictionaries,
                        audioResult,
                        parallaxResult,
                        characterResult
                    );

                    result.Maps[mapId] = mapResult;
                    processedCount++;
                    _logger.Log($"  Processed Map{mapId:D3}: {mapResult.UniversalMap.Name} " +
                               $"({mapResult.UniversalMap.Width}x{mapResult.UniversalMap.Height}, " +
                               $"{mapResult.UniversalMap.TotalNonEmptyTiles()} tiles)");
                }
                catch (Exception ex)
                {
                    _logger.LogError($"  Error processing Map{mapId:D3}", ex);
                    errorCount++;

                    // Fail-fast: throw to clean up all created files
                    throw new InvalidOperationException(
                        $"Failed to process Map{mapId:D3}: {ex.Message}", ex);
                }
            }

            services.Progress?.ReportProgress(1.0, "Map processing complete");

            _logger.Log($"\nMap processing summary: {processedCount} processed, {errorCount} errors");
            _logger.Log($"Total tiles across all maps: {result.TotalTiles}");

            return result;
        }
        catch (OperationCanceledException)
        {
            _logger.LogSection("MAP PROCESSOR - Processing cancelled");
            throw;
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            _logger.LogSection("MAP PROCESSOR - Fatal error");
            _logger.LogError("Fatal error during map processing", ex);
            throw;
        }
    }

    /// <summary>
    /// Builds a lookup from tileset ID to tile ID dictionary
    /// </summary>
    private Dictionary<int, Dictionary<int, ResolvedTile>> BuildTilesetDictionaryLookup(
        List<TilesetProcessingResult> tilesetResults)
    {
        var lookup = new Dictionary<int, Dictionary<int, ResolvedTile>>();

        foreach (var result in tilesetResults)
        {
            if (result.TileIdDictionary.Count > 0)
            {
                lookup[result.SourceTilesetId] = result.TileIdDictionary;
                _logger.Log($"  Tileset {result.SourceTilesetId} ({result.SourceTilesetName}): " +
                           $"{result.TileIdDictionary.Count} tile IDs");
            }
        }

        _logger.Log($"Built dictionary lookup for {lookup.Count} tileset(s)");
        return lookup;
    }

    /// <summary>
    /// Builds a mapping from source tileset IDs to output tileset indices.
    /// Empty tilesets are skipped, so output indices are compacted.
    /// </summary>
    private Dictionary<int, int> BuildTilesetIdMapping(
        List<TilesetProcessingResult> tilesetResults)
    {
        var mapping = new Dictionary<int, int>();

        // Sort by source ID to ensure consistent ordering
        var sortedResults = tilesetResults
            .Where(r => r.TileIdDictionary.Count > 0) // Only non-empty tilesets
            .OrderBy(r => r.SourceTilesetId)
            .ToList();

        for (int outputIndex = 0; outputIndex < sortedResults.Count; outputIndex++)
        {
            var result = sortedResults[outputIndex];
            mapping[result.SourceTilesetId] = outputIndex;
            _logger.Log($"  Tileset ID {result.SourceTilesetId} -> Output index {outputIndex}");
        }

        _logger.Log($"Built tileset ID mapping: {mapping.Count} tileset(s)");
        return mapping;
    }

    /// <summary>
    /// Process a single map file
    /// </summary>
    private MapProcessingResult ProcessSingleMap(
        int mapId,
        string filePath,
        Dictionary<int, RpgMakerMapInfo> mapInfos,
        Dictionary<int, Dictionary<int, ResolvedTile>> tilesetDictionaries,
        AudioProcessingResult? audioResult,
        ParallaxProcessingResult? parallaxResult,
        CharacterProcessingResult? characterResult)
    {
        // Load map data
        var mapData = _mapDataLoader.LoadMap(filePath);
        if (mapData == null)
        {
            throw new InvalidOperationException(
                $"Failed to load Map{mapId:D3} from {filePath}");
        }

        // Get map info for name
        string mapName = mapInfos.TryGetValue(mapId, out var mapInfo)
            ? mapInfo.Name ?? $"Map{mapId:D3}"
            : $"Map{mapId:D3}";

        int parentMapId = mapInfo?.ParentId ?? 0;
        int order = mapInfo?.Order ?? 0;

        // Check tileset exists
        int tilesetId = mapData.TilesetId;
        if (!tilesetDictionaries.TryGetValue(tilesetId, out var tileIdDictionary))
        {
            throw new InvalidOperationException(
                $"Map{mapId:D3} references tileset ID {tilesetId} which was not processed. " +
                $"Available tilesets: {string.Join(", ", tilesetDictionaries.Keys)}");
        }

        // Create tile ID resolver for this tileset
        var resolver = new RpgMakerTileIdResolver(tileIdDictionary);

        // Create universal map
        var universalMap = new UniversalMap(mapId, mapName, mapData.Width, mapData.Height, tilesetId)
        {
            ParentMapId = parentMapId,
            Order = order
        };

        // Process audio data
        ProcessAudioData(mapData, universalMap, audioResult);

        // Process parallax data
        ProcessParallaxData(mapData, universalMap, parallaxResult);

        // Process tile layers
        ProcessTileLayers(mapData, universalMap, resolver);

        // Process shadow and region data
        ProcessShadowAndRegionData(mapData, universalMap);

        // Process entities (events)
        ProcessEntities(mapData, universalMap, tileIdDictionary, characterResult);

        return new MapProcessingResult(universalMap, mapId, mapName, tilesetId);
    }

    /// <summary>
    /// Process audio data (BGM and BGS) for the map
    /// </summary>
    private void ProcessAudioData(
        RpgMakerMapData mapData,
        UniversalMap universalMap,
        AudioProcessingResult? audioResult)
    {
        // Process BGM if autoplay is enabled and audio data is valid
        if (mapData.AutoplayBgm && mapData.Bgm?.IsValid == true)
        {
            string? filePath = audioResult?.GetAudioPath("bgm", mapData.Bgm.Name);
            if (filePath != null)
            {
                universalMap.Bgm = UniversalAudio.FromRpgMaker(
                    mapData.Bgm.Name,
                    filePath,
                    mapData.Bgm.Volume,
                    mapData.Bgm.Pitch,
                    mapData.Bgm.Pan);
            }
            else
            {
                _logger.Log($"    Warning: BGM '{mapData.Bgm.Name}' not found in processed audio");
            }
        }

        // Process BGS if autoplay is enabled and audio data is valid
        if (mapData.AutoplayBgs && mapData.Bgs?.IsValid == true)
        {
            string? filePath = audioResult?.GetAudioPath("bgs", mapData.Bgs.Name);
            if (filePath != null)
            {
                universalMap.Bgs = UniversalAudio.FromRpgMaker(
                    mapData.Bgs.Name,
                    filePath,
                    mapData.Bgs.Volume,
                    mapData.Bgs.Pitch,
                    mapData.Bgs.Pan);
            }
            else
            {
                _logger.Log($"    Warning: BGS '{mapData.Bgs.Name}' not found in processed audio");
            }
        }
    }

    /// <summary>
    /// Process parallax data for the map
    /// </summary>
    private void ProcessParallaxData(
        RpgMakerMapData mapData,
        UniversalMap universalMap,
        ParallaxProcessingResult? parallaxResult)
    {
        // Skip if no parallax name is set
        if (string.IsNullOrEmpty(mapData.ParallaxName))
        {
            return;
        }

        // Look up the parallax info
        var parallaxInfo = parallaxResult?.GetParallaxInfo(mapData.ParallaxName);
        if (parallaxInfo == null)
        {
            _logger.Log($"    Warning: Parallax '{mapData.ParallaxName}' not found in processed parallaxes");
            return;
        }

        // Create the universal parallax data
        universalMap.Parallax = UniversalParallax.FromRpgMaker(
            mapData.ParallaxName,
            mapData.ParallaxLoopX,
            mapData.ParallaxLoopY,
            mapData.ParallaxSx,
            mapData.ParallaxSy,
            mapData.ParallaxShow,
            parallaxInfo.Width,
            parallaxInfo.Height);
    }

    /// <summary>
    /// Process the 4 tile layers from map data
    /// </summary>
    private void ProcessTileLayers(
        RpgMakerMapData mapData,
        UniversalMap universalMap,
        RpgMakerTileIdResolver resolver)
    {
        for (int layer = 0; layer < RpgMakerMapData.TileLayerCount; layer++)
        {
            var mapLayer = universalMap.Layers[layer];

            for (int y = 0; y < mapData.Height; y++)
            {
                for (int x = 0; x < mapData.Width; x++)
                {
                    int tileId = mapData.GetTileId(x, y, layer);

                    // Get region for ground layer tiles
                    int region = (layer == 0) ? mapData.GetRegion(x, y) : 0;

                    // Resolve the tile
                    var universalTile = resolver.ResolveTileId(tileId, region);
                    mapLayer.SetTile(x, y, universalTile);
                }
            }
        }
    }

    /// <summary>
    /// Process shadow and region data layers
    /// </summary>
    private void ProcessShadowAndRegionData(RpgMakerMapData mapData, UniversalMap universalMap)
    {
        for (int y = 0; y < mapData.Height; y++)
        {
            for (int x = 0; x < mapData.Width; x++)
            {
                // Shadow data - convert from RPG Maker bitflags to UniversalShadow
                int shadowBits = mapData.GetShadow(x, y);
                universalMap.SetShadowFromBits(x, y, shadowBits);

                // Log shadow mapping for debugging
                if (shadowBits != 0)
                {
                    var shadow = universalMap.GetShadow(x, y);
                    _logger.Log($"    Shadow at ({x},{y}): bits={shadowBits} (0b{Convert.ToString(shadowBits, 2).PadLeft(4, '0')}) -> {shadow}");
                }

                // Region data
                int region = mapData.GetRegion(x, y);
                universalMap.SetRegion(x, y, region);
            }
        }
    }

    /// <summary>
    /// Process entities (events) from the map
    /// </summary>
    private void ProcessEntities(
        RpgMakerMapData mapData,
        UniversalMap universalMap,
        Dictionary<int, ResolvedTile> tileIdDictionary,
        CharacterProcessingResult? characterResult)
    {
        if (mapData.Events == null || mapData.Events.Count == 0)
        {
            return;
        }

        // Create tile location lookup function for tile-based sprites
        (int pixelX, int pixelY, string spritesheetPath)? GetTileLocation(int tileId)
        {
            if (!tileIdDictionary.TryGetValue(tileId, out var resolvedTile))
                return null;

            const int tileSize = 48;
            return (
                resolvedTile.BaseTileColumn * tileSize,
                resolvedTile.BaseTileRow * tileSize,
                resolvedTile.SpritesheetPath
            );
        }

        foreach (var evt in mapData.Events)
        {
            // Skip null entries (RPG Maker events array is 1-indexed with nulls)
            if (evt == null) continue;

            var entity = new UniversalEntity
            {
                SourceEventId = evt.Id,
                Name = evt.Name,
                X = evt.X,
                Y = evt.Y,
                Note = evt.Note
            };

            // Convert pages to scripts with sprite models and commands
            if (evt.Pages != null)
            {
                for (int i = 0; i < evt.Pages.Count; i++)
                {
                    var page = evt.Pages[i];
                    var image = page?.Image;

                    // Create sprite model from page image data
                    var spriteModel = image != null
                        ? UniversalSpriteModelFactory.Create(
                            image.TileId,
                            image.CharacterName,
                            image.CharacterIndex,
                            image.Direction,
                            image.Pattern,
                            characterResult,
                            GetTileLocation)
                        : null;

                    // Parse event commands
                    var commands = RpgMakerCommandParser.Parse(page?.List);

                    entity.Scripts.Add(new UniversalEntityScript
                    {
                        PageIndex = i,
                        SourcePage = page,
                        SpriteModel = spriteModel,
                        Commands = commands
                    });
                }
            }

            universalMap.Entities.Add(entity);
        }

        if (universalMap.Entities.Count > 0)
        {
            _logger.Log($"    Processed {universalMap.Entities.Count} entities");
        }
    }
}
