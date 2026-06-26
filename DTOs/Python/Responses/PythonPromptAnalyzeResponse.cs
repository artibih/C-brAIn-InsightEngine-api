using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Responses
{
    public sealed class PythonPromptAnalyzeResponse
    {
        [JsonPropertyName("suggestions")]
        public List<PythonPromptSuggestionDto> Suggestions { get; set; } = new();
    }

    public sealed class PythonPromptSuggestionDto
    {
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("severity")]
        public string Severity { get; set; } = string.Empty;
    }
}
