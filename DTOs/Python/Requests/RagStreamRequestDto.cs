using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Requests
{
    public sealed class RagStreamRequestDto
    {
        [JsonPropertyName("question")]
        public string Question { get; set; } = "";
        [JsonPropertyName("user_id")]
        public string? UserId { get; set; }
        [JsonPropertyName("async_execution")]
        public bool AsyncExecution { get; set; } = true;
        [JsonPropertyName("dataset_paths")]
        public List<string> DatasetPaths { get; set; } = new();
        [JsonPropertyName("llm_selection")]
        public PythonLlmSelectionDto? LlmSelection { get; set; }
    }
}
