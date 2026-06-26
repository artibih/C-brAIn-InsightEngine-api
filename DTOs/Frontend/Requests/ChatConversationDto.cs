using Cbrain.DTOs.Common;

namespace Cbrain.DTOs.Frontend.Requests
{
    public sealed class ChatConversationDto
    {
        public Guid SessionId { get; set; }
        public string? Title { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<ChatMessageDto> Messages { get; set; } = new();
    }
}
