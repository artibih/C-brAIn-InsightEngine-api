using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Responses
{
    public sealed class PythonSessionSummaryResponse
    {
        [JsonPropertyName("summary")]
        public string Summary { get; set; } = string.Empty;
    }
}
