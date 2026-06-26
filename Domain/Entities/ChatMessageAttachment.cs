namespace Cbrain.Domain.Entities
{
    public class ChatMessageAttachment
    {
        public Guid Id { get; set; }

        public Guid ChatMessageId { get; set; }
        public Guid FileId { get; set; }

        public ChatMessage ChatMessage { get; set; } = default!;
        public FileMetadata File { get; set; } = default!;
    }
}
