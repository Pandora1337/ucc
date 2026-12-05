using ucc.Models.Crafting;
using ucc.Models;

namespace ucc.Components.ImportExport;

public class Config
{
    public Dictionary<string, Models.Item> Items { get; set; } = new();
    public Dictionary<Guid, Models.Recipe> Recipes { get; set; } = new();
    public List<Ingredient>? PlannedCrafts { get; set; } = null;
    public CraftingParams? CraftingParams { get; set; } = null;
    public CraftingData? CraftingData { get; set; } = null;
}