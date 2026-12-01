using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using ucc.Services;

namespace ucc.Components.ImportExport;

public partial class ImportTab
{
    [Inject] private InventoryService IS { get; set; } = null!;
    [Inject] private CraftingService CS { get; set; } = null!;
    [Inject] private IconService IconService { get; set; } = null!;

    private string CssInvalidClass => Stage == ImportStage.FileNotValid ? "is-invalid" : "";
    private string CssValidClass => Stage == ImportStage.FileValid ? "is-valid" : "";

    public ImportStage Stage = ImportStage.None;
    public enum ImportStage
    {
        None,
        FileNotValid,
        FileValid,
        Importing,
        Done,
    }

    private Config? config = null;

    public async Task LoadFile(InputFileChangeEventArgs e)
    {
        IBrowserFile? file = e.File;
        if (file == null)
        {
            Stage = ImportStage.None;
            return;
        }

        try
        {
            using Stream? stream = file.OpenReadStream(maxAllowedSize: 10 * 1024 * 1024);
            config = await JsonSerializer.DeserializeAsync<Config>(stream);
        }
        catch
        {
            Stage = ImportStage.FileNotValid;
            return;
        }

        if (config == null)
        {
            Stage = ImportStage.FileNotValid;
            return;
        }

        Stage = ImportStage.FileValid;
    }

    public bool IsDeletingIcons { get; set; } = true;
    public async Task ImportConfig()
    {
        // this SHOULD HAVE been checked by ImportStage.FileValid,
        // but if i ever forget about that this should help
        if (config == null)
            return;

        Stage = ImportStage.Importing;

        await IS.SetItems(config.Items);
        await IS.SetRecipes(config.Recipes);
        await CS.SetPlannedCrafts(config.PlannedCrafts);
        await CS.SetCraftingParams(config.CraftingParams);
        CS.ClearCraftingData();

        if (IsDeletingIcons)
        {
            await IconService.ClearIcons();
        }

        Stage = ImportStage.Done;
    }
}