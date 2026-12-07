using System.Text.Json;
using System.IO.Compression;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using ucc.Models;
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

    private readonly int MaxFileSize = 50 * 1024 * 1024;
    private bool CanOverwrite;

    private Config? config = null;
    private string ChosenConfig = "";
    private List<FileRecord> validatedFiles = [];
    private List<IBrowserFile> archives = [];

    #region Validation
    public async Task LoadFile(InputFileChangeEventArgs e)
    {
        CanOverwrite = false;
        ChosenConfig = "";
        validatedFiles.Clear();
        archives.Clear();
        config = null;

        var files = e.GetMultipleFiles();
        if (files.Count == 0)
        {
            Stage = ImportStage.None;
            return;
        }

        foreach (var file in files)
        {
            if (file.Size > MaxFileSize)
            {
                string humanReadable = StorageEstimate.StorageEstimate.GetHumanReadable(MaxFileSize);
                validatedFiles.Add(new(file.Name, false, $"File size exceeds {humanReadable}"));
                continue;
            }

            if (file.Name.EndsWith(".json"))
            {
                await ValidateConfigFile(file);
                continue;
            }

            if (file.Name.EndsWith(".icons.zip"))
            {
                validatedFiles.Add(new(file.Name, true, "Valid icon archive"));
                archives.Add(file);
                continue;
            }

            validatedFiles.Add(new(file.Name, false, "Unknown file format"));
        }

        bool HasValidFiles = !string.IsNullOrEmpty(ChosenConfig) || archives.Count > 0;
        Stage = HasValidFiles ? ImportStage.FileValid : ImportStage.FileNotValid;
    }

    private async Task ValidateConfigFile(IBrowserFile file)
    {
        if (!string.IsNullOrEmpty(ChosenConfig))
        {
            validatedFiles.Add(new(file.Name, false, "Config already imported"));
            return;
        }

        try
        {
            // Loads the json into memory before the "Import" button is pressed...
            // this is the only way to tell if the file is formatted properly
            using Stream? stream = file.OpenReadStream(maxAllowedSize: MaxFileSize);
            config = await JsonSerializer.DeserializeAsync<Config>(stream) ?? throw new InvalidCastException();
        }
        catch
        {
            validatedFiles.Add(new(file.Name, false, "Parsing error"));
            return;
        }

        ChosenConfig = file.Name;
        validatedFiles.Add(new(file.Name, true, "Valid config file"));
    }
    #endregion

    #region Import
    private async Task StartImport()
    {
        Stage = ImportStage.Importing;
        processedImages.Clear();

        await ImportConfig();
        foreach (var file in archives)
        {
            await ProcessZipFile(file);
        }

        Stage = ImportStage.Done;
    }

    public async Task ImportConfig()
    {
        if (config == null)
            return;

        await IconService.ClearIcons();
        await IS.SetItems(config.Items);
        await IS.SetRecipes(config.Recipes);
        await CS.SetPlannedCrafts(config.PlannedCrafts);
        await CS.SetCraftingParams(config.CraftingParams);
        CS.ClearCraftingData();

        processedImages.Add(new(ChosenConfig, true, "Config applied!"));
        config = null;
    }

    private List<FileRecord> processedImages = [];
    private async Task ProcessZipFile(IBrowserFile file)
    {
        await using var stream = file.OpenReadStream(maxAllowedSize: MaxFileSize);
        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream);
        memoryStream.Position = 0;

        using var archive = new ZipArchive(memoryStream, ZipArchiveMode.Read);
        foreach (var entry in archive.Entries)
        {
            // skips dirs
            if (string.IsNullOrEmpty(entry.Name))
                continue;

            // is it an image?
            var FileType = MimeHelper.GetMimeType(entry.Name);
            if (FileType == MimeHelper.DefaultType)
            {
                processedImages.Add(new(entry.Name, false, "Not an image!"));
                continue;
            }

            // does the icon id match an existing item?
            var IconId = Models.Item.NameToId(entry.Name.Split('.')[0]);
            if (!IS.ContainsItemId(IconId))
            {
                processedImages.Add(new(entry.Name, false, "No matching item!"));
                continue;
            }

            await using var entryStream = entry.Open();
            byte[] bytes = new byte[entry.Length];
            await entryStream.ReadExactlyAsync(bytes);

            await IconService.AddIcon(new Icon
            {
                Id = IconId,
                FileBytes = bytes,
                FileType = FileType,
            });

            processedImages.Add(new(entry.Name, true, "Successfully added!"));
        }

        archive.Dispose();
        stream.Dispose();
    }
    #endregion
}