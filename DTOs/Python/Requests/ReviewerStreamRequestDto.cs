using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Requests
{
    public sealed class ReviewerStreamRequestDto
    {
        [JsonPropertyName("dataset_paths")]
        public List<string> DatasetPaths { get; set; } = new();

        [JsonPropertyName("user_id")]
        public string? UserId { get; set; }

        [JsonPropertyName("async_execution")]
        public bool AsyncExecution { get; set; } = true;

        [JsonPropertyName("feedback")]
        public string Feedback { get; set; } = "";

        [JsonPropertyName("previous_reviews")]
        public ReviewerPreviousReviewsDto PreviousReviews { get; set; } = new();

        [JsonPropertyName("llm_selection")]
        public PythonLlmSelectionDto? LlmSelection { get; set; }

        [JsonPropertyName("review_parameters")]
        public ReviewerParameterSettingsDto ReviewParameters { get; set; } = new();
    }

    public sealed class ReviewerPreviousReviewsDto
    {
        [JsonPropertyName("events")]
        public List<object> Events { get; set; } = new();
    }

    public sealed class ReviewerParameterSettingsDto
    {
        [JsonPropertyName("tone")]
        public string Tone { get; set; } = "neutral";

        [JsonPropertyName("depth")]
        public string Depth { get; set; } = "detailed";

        [JsonPropertyName("persona")]
        public string Persona { get; set; } = "scientific_rigor_focus";
    }
}
