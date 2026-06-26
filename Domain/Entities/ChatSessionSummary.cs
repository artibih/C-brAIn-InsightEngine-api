namespace Cbrain.Domain.Entities
{
    public class ChatSessionSummary
    {
        public Guid Id { get; set; }

        public Guid SessionId { get; set; }
        public int OrganizationId { get; set; }
        public string UserId { get; set; } = default!;

        // Full summary of the conversation so far for this session
        public string SummaryText { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public bool IsDeleted { get; set; }

        public ChatSession Session { get; set; } = default!;
    }
}
