namespace Cbrain.DTOs.Common
{
    public class ChatAttachmentDto
    {
        public Guid Id { get; set; }
        public Guid FileId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string ContentType { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
    }
}
