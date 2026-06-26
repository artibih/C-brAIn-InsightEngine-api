using Cbrain.DTOs.Frontend.Requests;

namespace Cbrain.DTOs.Common
{
    /// <summary>
    /// One chunk (piece) of streamed assistant response.
    /// </summary>
    public class ChatStreamChunkDto
    {
        public Guid SessionId { get; set; }
        public string Delta { get; set; } = string.Empty;   // new generated text
        public bool IsFinalChunk { get; set; }              // false until last chunk
    }

    /// <summary>
    /// Sent when streaming is successfully completed.
    /// </summary>
    public class ChatStreamCompletedDto
    {
        public Guid SessionId { get; set; }
        public bool Success { get; set; }                   // should be true if no error
        public string? Message { get; set; }                // e.g. "Completed"
    }

    /// <summary>
    /// Sent when an error occurs during streaming.
    /// </summary>
    public class ChatStreamErrorDto
    {
        public Guid SessionId { get; set; }
        public string ErrorCode { get; set; } = string.Empty;  // e.g. "PYTHON_TIMEOUT"
        public string Message { get; set; } = string.Empty;    // user-facing explanation
    }

    public sealed class StartOrContinueSessionRequest
    {
        public Guid? SessionId { get; set; }          // null or empty = new chat
        public Guid? KnowledgeBaseId { get; set; }    // optional
        public Guid? ProjectId { get; set; }
        public string? Title { get; set; }
        public string Mode { get; set; } = "chat";
    }
}
