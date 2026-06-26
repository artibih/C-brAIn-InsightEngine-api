namespace Cbrain.Domain.Entities
{
    public class Project
    {
        public Guid Id { get; set; }
        public int OrganizationId { get; set; }
        public string? UserId { get; set; }

        public string Name { get; set; } = default!;
        public string? Description { get; set; }

        public string? Color { get; set; }
        public string? Icon { get; set; }

        public DateTime CreatedAt { get; set; }
        public bool IsDeleted { get; set; }

        public ICollection<ChatSession> ChatSessions { get; set; } = new List<ChatSession>();
    }
}
