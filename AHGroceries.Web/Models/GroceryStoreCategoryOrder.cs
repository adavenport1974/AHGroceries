using System.Text.Json.Serialization;

namespace AHGroceries.Web.Models;

public sealed class GroceryStoreCategoryOrder
{
    [JsonPropertyName("store_name")]
    public string StoreName { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty;

    [JsonPropertyName("sort_order")]
    public int SortOrder { get; set; }
}
