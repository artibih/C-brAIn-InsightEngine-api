
namespace Cbrain.DTOs.Frontend.Requests
{
    public sealed class ChatConversationSummaryDto
    {
        public Guid SessionId { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string? MatchingMessagePreview { get; set; }
    }

}
   

