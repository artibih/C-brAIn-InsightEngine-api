namespace Cbrain.Domain.Entities
{
  
    public class FileMetadata
    {
        public Guid Id { get; set; }

        public Guid? KnowledgeBaseId { get; set; }
        public int OrganizationId { get; set; }

        public string FileName { get; set; } = default!;        // original name
        public string StoredFileName { get; set; } = default!;  // unique name on disk

        public long FileSizeBytes { get; set; }
        public string ContentType { get; set; } = default!;

        public DateTime UploadedAt { get; set; }
        public string? UploadedByUserId { get; set; }

        public bool IsDeleted { get; set; }

        public string? ThumbnailStoredFileName { get; set; }  
        public string? ThumbnailContentType { get; set; }

        public KnowledgeBase KnowledgeBase { get; set; } = default!;
        public string BlobPath { get; set; } = default!;
        public string BlobUrl { get; set; } = default!;

    }

}
