using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Graph
{
    public sealed class SubgraphResponseDto
    {
        [JsonPropertyName("nodes")]
        public List<NodeDto> Nodes { get; set; } = new();

        [JsonPropertyName("edges")]
        public List<EdgeDto> Edges { get; set; } = new();

        [JsonPropertyName("truncated")]
        public TruncationInfoDto? Truncated { get; set; }
    }
}
