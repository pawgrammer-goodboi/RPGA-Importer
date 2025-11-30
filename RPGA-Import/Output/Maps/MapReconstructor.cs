using MAR.Game.RPGCore.Models.Maps;
using MAR.Game.Shared.Models.Natives;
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
    /// <returns>The reconstructed RPGA Map</returns>
    public Map ReconstructMap(
        UniversalMap universalMap,
        Dictionary<int, int> tilesetIdToOutputIndex)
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

        return map;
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
