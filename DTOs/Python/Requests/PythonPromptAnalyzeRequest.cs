using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Requests
{
    public sealed class PythonPromptAnalyzeRequest
    {
        [JsonPropertyName("prompt")]
        public string Prompt { get; set; } = string.Empty;

        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; } = true;
    }
}
