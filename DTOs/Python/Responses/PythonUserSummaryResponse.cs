using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Responses
{
    public sealed class PythonUserSummaryResponse
    {
        [JsonPropertyName("summary")]
        public string Summary { get; set; } = string.Empty;
    }
}
