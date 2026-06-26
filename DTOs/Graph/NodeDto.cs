using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Graph
{
    public sealed class NodeDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("label")]
        public string? Label { get; set; }

        [JsonPropertyName("properties")]
        public Dictionary<string, JsonElement> Properties { get; set; } = new();

        [JsonPropertyName("degree")]
        public int? Degree { get; set; }
    }
}
