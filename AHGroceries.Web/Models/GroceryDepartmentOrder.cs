using System.Text.Json.Serialization;

namespace AHGroceries.Web.Models;

public sealed class GroceryDepartmentOrder
{
    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty;

    [JsonPropertyName("sort_order")]
    public int SortOrder { get; set; }
}
