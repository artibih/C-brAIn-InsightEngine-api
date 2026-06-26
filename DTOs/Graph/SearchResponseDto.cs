using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Graph
{
    public sealed class SearchResponseDto
    {
        [JsonPropertyName("query")]
        public string Query { get; set; } = string.Empty;

        [JsonPropertyName("results")]
        public List<SearchHitDto> Results { get; set; } = new();

        /// <summary>Total matches the backend found before applying the limit.</summary>
        [JsonPropertyName("total")]
        public int Total { get; set; }

        /// <summary>Per-label match counts across the full unlimited result set.</summary>
        [JsonPropertyName("facets")]
        public Dictionary<string, int> Facets { get; set; } = new();

        /// <summary>Page size echoed by the Python API.</summary>
        [JsonPropertyName("limit")]
        public int Limit { get; set; }

        /// <summary>Page offset echoed by the Python API.</summary>
        [JsonPropertyName("offset")]
        public int Offset { get; set; }
    }
}
