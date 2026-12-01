using System.Text.Json.Serialization;

namespace AHGroceries.Web.Models;

public sealed class GroceryItem
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = "General";

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; } = 1;

    [JsonPropertyName("is_purchased")]
    public bool IsPurchased { get; set; }

    [JsonPropertyName("added_by")]
    public string AddedBy { get; set; } = "Me";

    [JsonPropertyName("sort_order")]
    public int SortOrder { get; set; }
}
