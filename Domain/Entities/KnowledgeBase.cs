namespace Cbrain.Domain.Entities
{
    public class KnowledgeBase
    {
        public Guid Id { get; set; }
        public int OrganizationId { get; set; }

        public string Name { get; set; } = default!;
        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; }
        public bool IsDeleted { get; set; }

        public ICollection<FileMetadata> Files { get; set; } = new List<FileMetadata>();
        public ICollection<ChatSession> ChatSessions { get; set; } = new List<ChatSession>();
    }
}
