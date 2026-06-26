using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Requests
{
    public sealed class PythonUserSummaryRequest
    {
        [JsonPropertyName("current_summary")]
        public string? CurrentSummary { get; set; }

        [JsonPropertyName("session_summaries")]
        public string[] SessionSummaries { get; set; } = Array.Empty<string>();
    }
}
