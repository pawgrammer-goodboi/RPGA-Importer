using MAR.Game.RPGCore.Models.Maps;
using MAR.Game.Shared.Models.Natives;
using MAR.Game.Shared.Models.Scripts;
using MAR.Game.Shared.Models.Scripts.Commands.Audio;
using RPGA_Import.Common;
using RPGA_Import.Output.Maps.CornerMappers;
using RPGA_Import.UniversalModels;
using RPGA_Import.UniversalModels.Maps;

namespace RPGA_Import.Output.Maps;

/// <summary>
/// Converts universal maps to RPGA Map format.
/// Handles tile corner mapping and source slot index assignment.
/// </summary>
public class MapReconstructor
{
    private readonly ILogger _logger;

    public MapReconstructor(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Converts a universal map to an RPGA Map.
    /// </summary>
    /// <param name="universalMap">The universal map to convert</param>
    /// <param name="tilesetIdToOutputIndex">Mapping from source tileset IDs to output indices</param>
    /// <param name="shadowSlotIndex">Optional shadow slot index for this map's tileset</param>
    /// <returns>The reconstructed RPGA Map</returns>
    public Map ReconstructMap(
        UniversalMap universalMap,
        Dictionary<int, int> tilesetIdToOutputIndex,
        int? shadowSlotIndex = null)
    {
        _logger.Log($"Reconstructing map: {universalMap.Name} ({universalMap.Width}x{universalMap.Height})");

        // Get the output tileset index from the mapping
        int outputTilesetIndex = -1;
        if (tilesetIdToOutputIndex.TryGetValue(universalMap.SourceTilesetId, out var mappedIndex))
        {
            outputTilesetIndex = mappedIndex;
        }
        else
        {
            _logger.Log($"  Warning: Source tileset ID {universalMap.SourceTilesetId} not found in mapping");
        }

        var map = new Map
        {
            ID = universalMap.SourceMapId,
            Width = universalMap.Width,
            Height = universalMap.Height,
            TilesetIndex = outputTilesetIndex
        };

        // Note: Map.Name is a LocalizationString type - setting it properly
        // will be implemented when the full database integration is done

        // Create layers
        // RPG Maker has 4 tile layers (0-3)
        // Layer 0 becomes the base layer with BaseHeight = 1
        // Layers 1-3 become upper layers with BaseHeight incrementing by 0.001

        // Create base layer from layer 0 (ground) with BaseHeight = 1
        map.BaseLayer = CreateMapLayer(universalMap, 0, "Base", baseHeight: 1.0f);

        // Create upper layers from layers 1-3 with incrementing heights
        for (int i = 1; i <= 3; i++)
        {
            float layerHeight = 1.0f + (i * 0.001f);
            var layer = CreateMapLayer(universalMap, i, $"Upper {i}", baseHeight: layerHeight);
            map.UpperLayers.Add(layer);
        }

        _logger.Log($"  Created 1 base layer, {map.UpperLayers.Count} upper layers");

        // Process shadows - creates a shadow layer if any shadows exist and we have a shadow slot
        if (shadowSlotIndex.HasValue)
        {
            ProcessMapShadows(universalMap, map, shadowSlotIndex.Value);
        }

        // Process audio
        ProcessMapAudio(universalMap, map);

        // Process parallax
        ProcessMapParallax(universalMap, map);

        return map;
    }

    /// <summary>
    /// Process shadow data for the map.
    /// Creates a shadow layer above the base layer if any shadows exist.
    /// </summary>
    /// <param name="universalMap">The universal map containing shadow data</param>
    /// <param name="map">The RPGA map to add the shadow layer to</param>
    /// <param name="shadowSlotIndex">The tileset slot index for the shadow spritesheet</param>
    private void ProcessMapShadows(UniversalMap universalMap, Map map, int shadowSlotIndex)
    {
        // Check if any shadows exist
        bool hasShadows = false;
        for (int i = 0; i < universalMap.Shadows.Count && !hasShadows; i++)
        {
            if (universalMap.Shadows[i].HasAnyShadow)
            {
                hasShadows = true;
            }
        }

        if (!hasShadows)
        {
            return;
        }

        int totalTiles = universalMap.Width * universalMap.Height;
        var shadowTiles = new List<Tile>(totalTiles);
        int shadowCount = 0;

        // Convert shadows to tiles in row-major order (y then x)
        for (int y = 0; y < universalMap.Height; y++)
        {
            for (int x = 0; x < universalMap.Width; x++)
            {
                var shadow = universalMap.GetShadow(x, y);
                var tile = ConvertShadowToTile(shadow, shadowSlotIndex);
                shadowTiles.Add(tile);

                if (shadow.HasAnyShadow)
                {
                    shadowCount++;
                    // Log the shadow to tile mapping
                    var corners = ShadowCornerMapper.MapShadowCorners(shadow);
                    if (corners != null)
                    {
                        _logger.Log($"    Shadow tile ({x},{y}): {shadow} -> coords=[{corners.NorthwestX},{corners.NorthwestY}, {corners.NortheastX},{corners.NortheastY}, {corners.SouthwestX},{corners.SouthwestY}, {corners.SoutheastX},{corners.SoutheastY}]");
                    }
                }
            }
        }

        // Create shadow layer - positioned just above the base layer
        // Base layer is at 1.0, so shadow layer is at 1.004 (Layer above everything else)
        var shadowLayer = new MapLayer
        {
            Name = "Shadows",
            Width = universalMap.Width,
            Height = universalMap.Height,
            BaseHeight = 1.004f,
            Tiles = shadowTiles
        };

        // Insert shadow layer at the beginning of upper layers
        map.UpperLayers.Insert(0, shadowLayer);

        _logger.Log($"  Created shadow layer with {shadowCount} shadow tiles (slot {shadowSlotIndex})");
    }

    /// <summary>
    /// Converts a UniversalShadow to an RPGA Tile using the shadow corner mapping.
    /// </summary>
    /// <param name="shadow">The shadow to convert</param>
    /// <param name="shadowSlotIndex">The tileset slot index for the shadow spritesheet</param>
    private static Tile ConvertShadowToTile(UniversalShadow shadow, int shadowSlotIndex)
    {
        var tile = new Tile();

        if (!shadow.HasAnyShadow)
        {
            // Empty shadow - return default tile with -1 sources
            return tile;
        }

        // Get shadow corner coordinates
        var corners = ShadowCornerMapper.MapShadowCorners(shadow);
        if (corners == null)
        {
            // Unknown shadow configuration - return empty tile
            return tile;
        }

        // Set corner positions
        tile.Northwest = new Point2D(corners.NorthwestX, corners.NorthwestY);
        tile.Northeast = new Point2D(corners.NortheastX, corners.NortheastY);
        tile.Southwest = new Point2D(corners.SouthwestX, corners.SouthwestY);
        tile.Southeast = new Point2D(corners.SoutheastX, corners.SoutheastY);

        // Shadow tiles use the shadow slot index for all corners
        tile.NorthwestSource = shadowSlotIndex;
        tile.NortheastSource = shadowSlotIndex;
        tile.SouthwestSource = shadowSlotIndex;
        tile.SoutheastSource = shadowSlotIndex;

        // Region is always 0 for shadows
        tile.Region = 0;

        return tile;
    }

    /// <summary>
    /// Process audio data (BGM and BGS) for the map.
    /// BGM is mapped to BackgroundMusic property.
    /// BGS is mapped to a PlayBackgroundEffectCommand in the EnterScript.
    /// </summary>
    private void ProcessMapAudio(UniversalMap universalMap, Map map)
    {
        // Process BGM -> BackgroundMusic (null means no autoplay BGM)
        if (universalMap.Bgm != null)
        {
            map.BackgroundMusic = CreateMusicFromUniversalAudio(universalMap.Bgm);
            _logger.Log($"  Set BackgroundMusic: {universalMap.Bgm.Name}");
        }

        // Process BGS -> PlayBackgroundEffectCommand in EnterScript (null means no autoplay BGS)
        if (universalMap.Bgs != null)
        {
            var bgsCommand = CreatePlayBackgroundEffectCommand(universalMap.Bgs);

            // Add the command to the enter script
            // Note: EnterScript.Commands is IReadOnlyList, so we need to create a new list
            var commands = new List<Command>(map.EnterScript.Commands ?? Array.Empty<Command>());
            commands.Add(bgsCommand);
            map.EnterScript.Commands = commands;

            // Enable override so the enter script is used
            map.OverrideEnterScript = true;

            _logger.Log($"  Added BGS to EnterScript: {universalMap.Bgs.Name}");
        }
    }

    /// <summary>
    /// Process parallax data for the map.
    /// Creates a parallax layer and adds it to LowerLayers at height 0.
    /// </summary>
    private void ProcessMapParallax(UniversalMap universalMap, Map map)
    {
        if (universalMap.Parallax == null)
        {
            return;
        }

        var parallax = universalMap.Parallax;

        // Create the parallax layer
        var parallaxLayer = new MapLayer
        {
            Name = "Parallax",
            Width = universalMap.Width,
            Height = universalMap.Height,
            BaseHeight = 0,
            IsParallax = true,
            ParallaxVelocityX = parallax.ScrollSpeedX,
            ParallaxVelocityY = parallax.ScrollSpeedY,
            ParallaxSource = new CharacterModel
            {
                Name = parallax.FilePath,
                SpriteFrames = 1,
                SpriteOrientation = DirectionOrientation.None,
                SpriteRegion = new Rectangle2D(0, 0, parallax.Width, parallax.Height)
            },
            // Initialize with empty tiles (parallax layer doesn't use tiles)
            Tiles = new List<Tile>()
        };

        // Add to LowerLayers
        map.LowerLayers.Add(parallaxLayer);

        _logger.Log($"  Added parallax layer: {parallax.FilePath} ({parallax.Width}x{parallax.Height}, scroll=({parallax.ScrollSpeedX},{parallax.ScrollSpeedY}))");
    }

    /// <summary>
    /// Creates an RPGA Music object from UniversalAudio
    /// </summary>
    private static Music CreateMusicFromUniversalAudio(UniversalAudio audio)
    {
        return new Music
        {
            Name = audio.FilePath,
            Volume = audio.Volume,
            Pitch = audio.Pitch,
            Pan = audio.Pan,
            IsLooping = true
        };
    }

    /// <summary>
    /// Creates a PlayBackgroundEffectCommand from UniversalAudio
    /// </summary>
    private static PlayBackgroundEffectCommand CreatePlayBackgroundEffectCommand(UniversalAudio audio)
    {
        return new PlayBackgroundEffectCommand
        {
            Value = new Sound
            {
                Name = audio.FilePath,
                Volume = audio.Volume,
                Pitch = audio.Pitch,
                Pan = audio.Pan
            }
        };
    }

    /// <summary>
    /// Creates a MapLayer from a universal map layer
    /// </summary>
    /// <param name="universalMap">The universal map containing the layer</param>
    /// <param name="layerIndex">Index of the layer in the universal map</param>
    /// <param name="layerName">Display name for the layer</param>
    /// <param name="baseHeight">Base height for the layer (default 0)</param>
    private MapLayer CreateMapLayer(UniversalMap universalMap, int layerIndex, string layerName, float baseHeight = 0.0f)
    {
        var universalLayer = universalMap.Layers[layerIndex];

        int totalTiles = universalMap.Width * universalMap.Height;
        var tiles = new List<Tile>(totalTiles);

        // Convert tiles in row-major order (y then x)
        for (int y = 0; y < universalMap.Height; y++)
        {
            for (int x = 0; x < universalMap.Width; x++)
            {
                var universalTile = universalLayer.GetTile(x, y);
                var tile = ConvertTile(universalTile, universalMap, x, y);
                tiles.Add(tile);
            }
        }

        return new MapLayer
        {
            Name = layerName,
            Width = universalMap.Width,
            Height = universalMap.Height,
            BaseHeight = baseHeight,
            Tiles = tiles
        };
    }

    /// <summary>
    /// Converts a universal tile to an RPGA Tile.
    /// Maps corner coordinates and assigns source slot indices.
    /// </summary>
    private Tile ConvertTile(UniversalTile universalTile, UniversalMap universalMap, int x, int y)
    {
        var tile = new Tile();

        if (universalTile.IsEmpty)
        {
            // Empty tile - use default values (-1 for sources)
            return tile;
        }

        // Get corner coordinates
        var corners = TileCornerMapper.MapTileCorners(universalTile);

        if (corners == null)
        {
            // Couldn't map corners - return empty tile
            return tile;
        }

        // Set corner positions (using Point2D from MAR.Game.Shared.Models.Natives)
        tile.Northwest = new Point2D(corners.Northwest.X, corners.Northwest.Y);
        tile.Northeast = new Point2D(corners.Northeast.X, corners.Northeast.Y);
        tile.Southwest = new Point2D(corners.Southwest.X, corners.Southwest.Y);
        tile.Southeast = new Point2D(corners.Southeast.X, corners.Southeast.Y);

        // Set source indices (tileset slot index)
        int sourceIndex = GetSourceIndex(universalTile);
        tile.NorthwestSource = sourceIndex;
        tile.NortheastSource = sourceIndex;
        tile.SouthwestSource = sourceIndex;
        tile.SoutheastSource = sourceIndex;

        // Set region from universal map
        tile.Region = universalMap.GetRegion(x, y);

        return tile;
    }

    /// <summary>
    /// Gets the tileset source index for a tile.
    /// Converts the slot category and order to RPGA-specific slot indices.
    /// RPGA slot layout: 0-2 Animated, 3-5 Terraforming, 6-8 Structural, 9+ Flat
    /// </summary>
    private int GetSourceIndex(UniversalTile universalTile)
    {
        if (universalTile.IsEmpty || universalTile.ResolvedTile == null)
        {
            return -1;
        }

        var resolved = universalTile.ResolvedTile;
        return resolved.SlotCategory switch
        {
            TilesetSlotCategory.Animated => 0 + resolved.SlotOrder,      // 0-2
            TilesetSlotCategory.Terraforming => 3 + resolved.SlotOrder,  // 3-5
            TilesetSlotCategory.Structural => 6 + resolved.SlotOrder,    // 6-8
            TilesetSlotCategory.Flat => 9 + resolved.SlotOrder,          // 9+
            _ => -1
        };
    }
}
