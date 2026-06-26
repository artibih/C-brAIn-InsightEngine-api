using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Requests
{
    public sealed class PythonSessionSummaryRequest
    {
        [JsonPropertyName("previous_summary")]
        public string? CurrentSummary { get; set; }

        [JsonPropertyName("new_messages")]
        public PythonChatMessageDto[] Messages { get; set; } = Array.Empty<PythonChatMessageDto>();
    }
}
