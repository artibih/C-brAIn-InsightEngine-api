namespace Cbrain.Domain.Entities
{
    public class ChatMessage
    {
        public Guid Id { get; set; }

        public Guid SessionId { get; set; }
        public string Role { get; set; } = default!;   // "user", "assistant", "system"
        public string Content { get; set; } = default!;

        public string? UserId { get; set; }
        public DateTime CreatedAt { get; set; }

        // Per-message feedback (optional, submitted by the requesting user)
        public int? Rating { get; set; }
        public string? FeedbackComment { get; set; }

        public bool IsSummarized { get; set; } = false;
        public bool IsDeleted { get; set; }

        public ChatSession Session { get; set; } = default!;

        public ICollection<ChatMessageAttachment> Attachments { get; set; }
            = new List<ChatMessageAttachment>();
    }
}
