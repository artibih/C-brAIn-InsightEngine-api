namespace Cbrain.DTOs.Frontend.Requests
{
    public sealed class SendMessageReviewerRequest
    {
        public Guid? SessionId { get; set; }
        public string Message { get; set; } = "";
        public bool AsyncExecution { get; set; } = true;
        public LlmSelectionRequest? LlmSelection { get; set; }
        public List<Guid>? AttachmentFileIds { get; set; }
        public string? Feedback { get; set; }
        public ReviewerParameterSettingsRequest? ReviewParameters { get; set; }
    }

    public sealed class ReviewerParameterSettingsRequest
    {
        public string? Tone { get; set; }
        public string? Depth { get; set; }
        public string? Persona { get; set; }
    }
}
