using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Graph
{
    public sealed class StatsResponseDto
    {
        [JsonPropertyName("node_total")]
        public long NodeTotal { get; set; }

        [JsonPropertyName("relationship_total")]
        public long RelationshipTotal { get; set; }

        [JsonPropertyName("nodes_by_label")]
        public Dictionary<string, long> NodesByLabel { get; set; } = new();

        [JsonPropertyName("relationships_by_type")]
        public Dictionary<string, long> RelationshipsByType { get; set; } = new();
    }
}
