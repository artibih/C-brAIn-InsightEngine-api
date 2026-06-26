using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Requests
{
    public sealed class HypothesisTestRequestDto
    {
        [JsonPropertyName("hypothesis")]
        public string Hypothesis { get; set; } = "";
        [JsonPropertyName("dataset_paths")]
        public List<string> DatasetPaths { get; set; } = new();
        [JsonPropertyName("user_id")]
        public string? UserId { get; set; }
        [JsonPropertyName("async_execution")]
        public bool AsyncExecution { get; set; } = true;
        [JsonPropertyName("feedback")]
        public string? Feedback { get; set; }
        [JsonPropertyName("context")]
        public Dictionary<string, object>? Context { get; set; }
        [JsonPropertyName("llm_selection")]
        public PythonLlmSelectionDto? LlmSelection { get; set; }
    }
}
