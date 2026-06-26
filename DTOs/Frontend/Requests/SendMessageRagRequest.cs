namespace Cbrain.DTOs.Frontend.Requests
{
    public sealed class SendMessageRagRequest
    {
        public Guid? SessionId { get; set; }     
        public string Message { get; set; } = ""; 
        public bool AsyncExecution { get; set; } = true;
        public LlmSelectionRequest? LlmSelection { get; set; }
        public List<Guid>? AttachmentFileIds { get; set; }
    }
}
