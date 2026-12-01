using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ucc.Services;

namespace ucc.Components.ImportExport;

public partial class ExportTab
{
    [Inject] private InventoryService IS { get; set; } = null!;
    [Inject] private CraftingService CS { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;

    private readonly string defaultFilename = "ucc-config";
    private string FileName { get; set; } = "";

    private bool IsPlannedCraftsIncluded { get; set; } = true;
    private bool IsCraftingParamsIncluded { get; set; } = true;
    private bool IsIndented { get; set; } = false;

    private async Task ExportConfig()
    {
        Config config = new()
        {
            Items = IS.GetItems(),
            Recipes = IS.GetRecipes(),
            CraftingParams = IsCraftingParamsIncluded ? CS.CraftingParams : null,
            PlannedCrafts = IsPlannedCraftsIncluded ? CS.PlannedCrafts : null,
        };

        string? json = JsonSerializer.Serialize(config, new JsonSerializerOptions
        {
            WriteIndented = IsIndented,
        });

        byte[]? bytes = Encoding.UTF8.GetBytes(json);
        string newFilename = string.IsNullOrEmpty(FileName) ? defaultFilename : FileName;
        await JS.InvokeVoidAsync("downloadFileBytes", $"{newFilename}.json", bytes);
    }
}