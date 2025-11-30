using System.Collections.ObjectModel;
using MAR.Game.RPGCore.Models.Maps;
using RPGA_Import.Common;

namespace RPGA_Import.Output;

/// <summary>
/// Reconstructs MAR.Game.RPGCore.Models.Maps.Tileset objects from generated tileset details.
///
/// This class works entirely with OutputSlotType (output format) and has no knowledge of
/// input formats (e.g., RPG Maker sheet types). The caller is responsible for mapping
/// input formats to output slot types before calling this class.
/// </summary>
public class TilesetReconstructor
{
    private readonly ILogger _logger;

    public TilesetReconstructor(ILogger logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Reconstruct a complete Tileset object from tileset name/metadata and generated details.
    /// </summary>
    /// <param name="tilesetName">Name of the tileset</param>
    /// <param name="tilesetMetadata">Optional metadata/notes for the tileset</param>
    /// <param name="generatedDetails">Details keyed by output slot type</param>
    public Tileset ReconstructTileset(
        string tilesetName,
        string? tilesetMetadata,
        Dictionary<OutputSlotType, List<TilesetDetails>> generatedDetails)
    {
        var tileset = new Tileset
        {
            Name = tilesetName,
            Metadata = tilesetMetadata
        };

        // Map tileset details to appropriate slots based on output slot type
        MapAnimatedSlots(tileset, generatedDetails);
        MapTerraformingSlots(tileset, generatedDetails);
        MapStructureSlots(tileset, generatedDetails);
        MapFlatSlots(tileset, generatedDetails);

        _logger.Log($"[Tileset Reconstruction] Created Tileset '{tileset.Name}'");
        _logger.Log($"  Animated: A={tileset.AnimatedSlotA != null}, B={tileset.AnimatedSlotB != null}, C={tileset.AnimatedSlotC != null}");
        _logger.Log($"  Terraforming: A={tileset.TerraformingSlotA != null}, B={tileset.TerraformingSlotB != null}, C={tileset.TerraformingSlotC != null}");
        _logger.Log($"  Structure: A={tileset.StructureSlotA != null}, B={tileset.StructureSlotB != null}, C={tileset.StructureSlotC != null}");
        _logger.Log($"  Flat Slots: {tileset.FlatSlots?.Count ?? 0}");

        return tileset;
    }

    /// <summary>
    /// Map AnimatedTilesetDetails to AnimatedSlotA/B/C
    /// </summary>
    private void MapAnimatedSlots(
        Tileset tileset,
        Dictionary<OutputSlotType, List<TilesetDetails>> generatedDetails)
    {
        if (!generatedDetails.TryGetValue(OutputSlotType.Animated, out var details))
            return;

        var slotIndex = 0;
        foreach (var detail in details)
        {
            if (detail is AnimatedTilesetDetails animatedDetail)
            {
                // Set metadata to null (only top-level tileset has metadata)
                animatedDetail.Metadata = null;

                // Assign to slot
                switch (slotIndex)
                {
                    case 0:
                        tileset.AnimatedSlotA = animatedDetail;
                        break;
                    case 1:
                        tileset.AnimatedSlotB = animatedDetail;
                        break;
                    case 2:
                        tileset.AnimatedSlotC = animatedDetail;
                        break;
                }

                slotIndex++;
                if (slotIndex >= 3) return;
            }
        }
    }

    /// <summary>
    /// Map TerraformingTilesetDetails to TerraformingSlotA/B/C
    /// </summary>
    private void MapTerraformingSlots(
        Tileset tileset,
        Dictionary<OutputSlotType, List<TilesetDetails>> generatedDetails)
    {
        if (!generatedDetails.TryGetValue(OutputSlotType.Terraforming, out var details))
            return;

        var slotIndex = 0;
        foreach (var detail in details)
        {
            if (detail is TerraformingTilesetDetails terraformingDetail)
            {
                // Set metadata to null (only top-level tileset has metadata)
                terraformingDetail.Metadata = null;

                // Assign to slot
                switch (slotIndex)
                {
                    case 0:
                        tileset.TerraformingSlotA = terraformingDetail;
                        break;
                    case 1:
                        tileset.TerraformingSlotB = terraformingDetail;
                        break;
                    case 2:
                        tileset.TerraformingSlotC = terraformingDetail;
                        break;
                }

                slotIndex++;
                if (slotIndex >= 3) return;
            }
        }
    }

    /// <summary>
    /// Map StructureTilesetDetails to StructureSlotA/B/C
    /// </summary>
    private void MapStructureSlots(
        Tileset tileset,
        Dictionary<OutputSlotType, List<TilesetDetails>> generatedDetails)
    {
        if (!generatedDetails.TryGetValue(OutputSlotType.Structural, out var details))
            return;

        var slotIndex = 0;
        foreach (var detail in details)
        {
            if (detail is StructureTilesetDetails structureDetail)
            {
                // Set metadata to null (only top-level tileset has metadata)
                structureDetail.Metadata = null;

                // Assign to slot
                switch (slotIndex)
                {
                    case 0:
                        tileset.StructureSlotA = structureDetail;
                        break;
                    case 1:
                        tileset.StructureSlotB = structureDetail;
                        break;
                    case 2:
                        tileset.StructureSlotC = structureDetail;
                        break;
                }

                slotIndex++;
                if (slotIndex >= 3) return;
            }
        }
    }

    /// <summary>
    /// Map basic TilesetDetails to FlatSlots
    /// </summary>
    private void MapFlatSlots(
        Tileset tileset,
        Dictionary<OutputSlotType, List<TilesetDetails>> generatedDetails)
    {
        tileset.FlatSlots = new ObservableCollection<TilesetDetails>();

        if (!generatedDetails.TryGetValue(OutputSlotType.Basic, out var details))
            return;

        foreach (var detail in details)
        {
            // Set metadata to null (only top-level tileset has metadata)
            detail.Metadata = null;

            // Add to flat slots
            tileset.FlatSlots.Add(detail);
        }
    }

    /// <summary>
    /// Serialize a Tileset object to JSON
    /// </summary>
    /// <param name="tileset">The tileset to serialize</param>
    /// <param name="outputPath">Path to write the JSON file</param>
    public void SaveTilesetToJson(Tileset tileset, string outputPath)
    {
        var options = new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        string json = System.Text.Json.JsonSerializer.Serialize(tileset, options);
        File.WriteAllText(outputPath, json);

        _logger.Log($"  Saved Tileset to: {outputPath}");
    }
}
