using System.Text.Json;
using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Graph
{
    public sealed class EdgeDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("source")]
        public string Source { get; set; } = string.Empty;

        [JsonPropertyName("target")]
        public string Target { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("properties")]
        public Dictionary<string, JsonElement> Properties { get; set; } = new();
    }
}
