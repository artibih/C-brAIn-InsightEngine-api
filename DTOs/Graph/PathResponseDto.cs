using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Graph
{
    public sealed class PathResponseDto
    {
        [JsonPropertyName("found")]
        public bool Found { get; set; }

        [JsonPropertyName("nodes")]
        public List<NodeDto> Nodes { get; set; } = new();

        [JsonPropertyName("edges")]
        public List<EdgeDto> Edges { get; set; } = new();

        [JsonPropertyName("length")]
        public int? Length { get; set; }
    }
}
