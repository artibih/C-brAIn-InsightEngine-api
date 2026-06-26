using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Graph
{
    public sealed class NodeBatchResponseDto
    {
        [JsonPropertyName("nodes")]
        public List<NodeDto> Nodes { get; set; } = new();
    }
}
