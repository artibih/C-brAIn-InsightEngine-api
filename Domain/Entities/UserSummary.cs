namespace Cbrain.Domain.Entities
{
    public class UserSummary
    {
        public Guid Id { get; set; }

        public int OrganizationId { get; set; }
        public string UserId { get; set; } = default!;

        // Global “memory” of this user across sessions
        public string SummaryText { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public bool IsDeleted { get; set; }
    }
}
