using Microsoft.JSInterop;
using TG.Blazor.IndexedDB;

namespace ucc.Data;

public static class IndexedDB
{
    public readonly static string Items = "Items";
    public readonly static string Recipes = "Recipes";
    public readonly static string Icons = "Icons";

    public static void Inventory(DbStore dbStore)
    {
        dbStore.DbName = "Inventory";
        dbStore.Version = 2;
        dbStore.Stores.Add(new StoreSchema
        {
            Name = Items,
            PrimaryKey = new IndexSpec { Name = "id", KeyPath = "id", Auto = false, Unique = true },
            Indexes = new List<IndexSpec>
                    {
                        new IndexSpec{ Name="byName", KeyPath = "name", Auto = false, Unique = false },
                        new IndexSpec{ Name="byDate", KeyPath = "dateModified", Auto = false, Unique = false },
                    }
        });

        dbStore.Stores.Add(new StoreSchema
        {
            Name = Recipes,
            PrimaryKey = new IndexSpec { Name = "guid", KeyPath = "guid", Unique = true}
        });

        dbStore.Stores.Add(new StoreSchema
        {
            Name = Icons,
            PrimaryKey = new IndexSpec { Name = "id", KeyPath = "id", Unique = true },
        });
    }

    private sealed record BatchResult<T>(List<T>? Items, bool Done, object? LastKey);
    public static async IAsyncEnumerable<T?> StreamRecordsAsync<T>(IJSRuntime JS, string dbName, string storeName, int batchSize = 50)
    {
        // importing globally for now, since Safari doesnt like this module in particular
        // why? i have no idea

        // var module = await JS.InvokeAsync<IJSObjectReference>("import", "./js/idb-iterator.js");
        try
        {
            object? lastKey = null;
            bool done = false;
            while (!done)
            {
                var batchResult = await JS.InvokeAsync<BatchResult<T>>("getRecordBatch", dbName, storeName, lastKey, batchSize);
                if (batchResult.Items is not null)
                {
                    foreach (var item in batchResult.Items)
                    {
                        yield return item;
                    }
                }

                done = batchResult.Done;
                lastKey = batchResult.LastKey;
            }
        }
        finally
        {
            await JS.InvokeVoidAsync("closeDb");
            // await module.DisposeAsync();
        }
    }
}