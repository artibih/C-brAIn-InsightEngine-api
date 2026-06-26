using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Requests
{
    public sealed class PythonLlmSelectionDto
    {
        [JsonPropertyName("provider")]
        public string Provider { get; set; } = "";

        [JsonPropertyName("model_key")]
        public string ModelKey { get; set; } = "";
    }
}
