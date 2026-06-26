using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Graph
{
    public sealed class TruncationInfoDto
    {
        [JsonPropertyName("nodes")]
        public bool Nodes { get; set; }

        [JsonPropertyName("hidden_neighbors")]
        public int HiddenNeighbors { get; set; }
    }
}
