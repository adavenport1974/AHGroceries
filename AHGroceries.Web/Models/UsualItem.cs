using System.Text.Json.Serialization;

namespace AHGroceries.Web.Models;

public sealed class UsualItem
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; set; } = "General";

    [JsonIgnore]
    public bool IsOnList { get; set; }
}
