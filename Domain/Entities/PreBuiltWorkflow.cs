namespace Cbrain.Domain.Entities
{
    public sealed class PreBuiltWorkflow
    {
        public Guid Id { get; set; }
        public int OrganizationId { get; set; }

        public string Question { get; set; } = default!;
        public Guid? FileId { get; set; }
        public string? FilePath { get; set; }
        public string? Note { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public bool IsDeleted { get; set; }

        public FileMetadata? File { get; set; }
    }
}
