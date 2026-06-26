namespace Cbrain.DTOs.Common
{
    public sealed class UploadedFileDto
    {
        public Guid FileId { get; set; }
        public string FileName { get; set; } = string.Empty;    // original file name
        public string ContentType { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public string BlobUrl { get; set; } = string.Empty;
        public byte[]? Content { get; set; }
    }
}
