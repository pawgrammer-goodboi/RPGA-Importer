using System.Collections.ObjectModel;
using MAR.Game.RPGCore.Models.Maps;
using RPGA_Import.Input;

namespace RPGA_Import.Output;

/// <summary>
/// Reconstructs MAR.Game.RPGCore.Models.Maps.Tileset objects from RPG Maker data and generated tileset details
/// </summary>
public class TilesetReconstructor
{
    /// <summary>
    /// Reconstruct a complete Tileset object from RPG Maker tileset data and generated details
    /// </summary>
    public Tileset ReconstructTileset(
        TilesetData rpgMakerTileset,
        Dictionary<TilesetSheetType, List<TilesetDetails>> generatedDetails)
    {
        var tileset = new Tileset
        {
            Name = rpgMakerTileset.Name,
            Metadata = rpgMakerTileset.Note
        };

        // Map tileset details to appropriate slots
        MapAnimatedSlots(tileset, generatedDetails);
        MapTerraformingSlots(tileset, generatedDetails);
        MapStructureSlots(tileset, generatedDetails);
        MapFlatSlots(tileset, generatedDetails);

        Console.WriteLine($"[Tileset Reconstruction] Created Tileset '{tileset.Name}'");
        Console.WriteLine($"  Animated: A={tileset.AnimatedSlotA != null}, B={tileset.AnimatedSlotB != null}, C={tileset.AnimatedSlotC != null}");
        Console.WriteLine($"  Terraforming: A={tileset.TerraformingSlotA != null}, B={tileset.TerraformingSlotB != null}, C={tileset.TerraformingSlotC != null}");
        Console.WriteLine($"  Structure: A={tileset.StructureSlotA != null}, B={tileset.StructureSlotB != null}, C={tileset.StructureSlotC != null}");
        Console.WriteLine($"  Flat Slots: {tileset.FlatSlots?.Count ?? 0}");

        return tileset;
    }

    /// <summary>
    /// Map AnimatedTilesetDetails to AnimatedSlotA/B/C
    /// A1 tilesets go here
    /// </summary>
    private void MapAnimatedSlots(
        Tileset tileset,
        Dictionary<TilesetSheetType, List<TilesetDetails>> generatedDetails)
    {
        var animatedSlots = new[] { TilesetSheetType.A1 };
        var slotIndex = 0;

        foreach (var sheetType in animatedSlots)
        {
            if (!generatedDetails.TryGetValue(sheetType, out var details))
                continue;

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
    }

    /// <summary>
    /// Map TerraformingTilesetDetails to TerraformingSlotA/B/C
    /// A2 tilesets go here (A1 also creates terraforming, but it's AnimatedTilesetDetails)
    /// </summary>
    private void MapTerraformingSlots(
        Tileset tileset,
        Dictionary<TilesetSheetType, List<TilesetDetails>> generatedDetails)
    {
        var terraformingSheets = new[] { TilesetSheetType.A2 };
        var slotIndex = 0;

        foreach (var sheetType in terraformingSheets)
        {
            if (!generatedDetails.TryGetValue(sheetType, out var details))
                continue;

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
    }

    /// <summary>
    /// Map StructureTilesetDetails to StructureSlotA/B/C
    /// A3 and A4 tilesets go here
    /// </summary>
    private void MapStructureSlots(
        Tileset tileset,
        Dictionary<TilesetSheetType, List<TilesetDetails>> generatedDetails)
    {
        var structureSheets = new[] { TilesetSheetType.A3, TilesetSheetType.A4 };
        var slotIndex = 0;

        foreach (var sheetType in structureSheets)
        {
            if (!generatedDetails.TryGetValue(sheetType, out var details))
                continue;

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
    }

    /// <summary>
    /// Map basic TilesetDetails to FlatSlots
    /// A5, B, C, D, E tilesets go here
    /// </summary>
    private void MapFlatSlots(
        Tileset tileset,
        Dictionary<TilesetSheetType, List<TilesetDetails>> generatedDetails)
    {
        var flatSheets = new[]
        {
            TilesetSheetType.A5,
            TilesetSheetType.B,
            TilesetSheetType.C,
            TilesetSheetType.D,
            TilesetSheetType.E
        };

        tileset.FlatSlots = new ObservableCollection<TilesetDetails>();

        foreach (var sheetType in flatSheets)
        {
            if (!generatedDetails.TryGetValue(sheetType, out var details))
                continue;

            foreach (var detail in details)
            {
                // Set metadata to null (only top-level tileset has metadata)
                detail.Metadata = null;

                // Add to flat slots
                tileset.FlatSlots.Add(detail);
            }
        }
    }

    /// <summary>
    /// Serialize a Tileset object to JSON
    /// </summary>
    public void SaveTilesetToJson(Tileset tileset, string outputPath)
    {
        var options = new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        string json = System.Text.Json.JsonSerializer.Serialize(tileset, options);
        File.WriteAllText(outputPath, json);

        Console.WriteLine($"  ✓ Saved Tileset to: {outputPath}");
    }
}
