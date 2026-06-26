using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Graph
{
    public sealed class SearchHitDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("label")]
        public string Label { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("degree")]
        public int Degree { get; set; }
    }
}
