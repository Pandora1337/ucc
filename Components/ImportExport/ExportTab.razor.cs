using System.Text;
using System.Text.Json;
using System.IO.Compression;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using ucc.Services;

namespace ucc.Components.ImportExport;

public partial class ExportTab
{
    [Inject] private InventoryService IS { get; set; } = null!;
    [Inject] private CraftingService CS { get; set; } = null!;
    [Inject] private IconService IconService { get; set; } = null!;
    [Inject] private IJSRuntime JS { get; set; } = null!;

    private readonly string defaultFilename = "ucc-config";
    private string FileName { get; set; } = "";

    private bool IsPlannedCraftsIncluded { get; set; } = true;
    private bool IsCraftingParamsIncluded { get; set; } = true;
    private bool IsIndented { get; set; } = false;
    private bool IsIconsIncluded { get; set; } = true;

    private bool isProcessing;
    private async Task StartExport()
    {
        isProcessing = true;

        await ExportConfig();
        if (IsIconsIncluded)
        {
            await ExportImagesAsZip();
        }

        isProcessing = false;
    }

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
        await JS.InvokeVoidAsync("downloadFileBytes", $"{newFilename}.json", bytes, "application/json");
    }

    private async Task ExportImagesAsZip()
    {
        // 50MB, doubles to 100MB when passing to JS
        int thresholdSize = 50 * 1024 * 1024;
        int currentSize = 0;
        int batchIndex = 1;

        MemoryStream memoryStream;
        ZipArchive archive;
        CreateArchive();

        try
        {
            await foreach (var icon in IconService.GetIconsAsync())
            {
                var size = icon.FileBytes.Length;
                if (currentSize + size >= thresholdSize)
                {
                    await DownloadArchive();
                    CreateArchive();
                    currentSize = 0;
                }

                string fileName = icon.Id + MimeHelper.GetExtension(icon.FileType);
                var entry = archive.CreateEntry(fileName, CompressionLevel.Optimal);
                using var entryStream = entry.Open();
                await entryStream.WriteAsync(icon.FileBytes.AsMemory(0, size));
                currentSize += size;
            }

            if (memoryStream.Length > 0 && currentSize > 0)
            {
                await DownloadArchive();
            }
        }
        finally
        {
            archive.Dispose();
            memoryStream.Dispose();
        }

        async Task DownloadArchive()
        {
            archive.Dispose();
            memoryStream.Position = 0;

            string zipName = string.IsNullOrEmpty(FileName) ? defaultFilename : FileName;
            using var streamRef = new DotNetStreamReference(memoryStream);
            await JS.InvokeVoidAsync("downloadFileStream", $"{zipName}_{batchIndex++}.icons.zip", streamRef, "application/zip");
            
            memoryStream.Dispose();
            await Task.Delay(500);
        }

        void CreateArchive()
        {
            memoryStream = new MemoryStream();
            archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true);
        }
    }
}