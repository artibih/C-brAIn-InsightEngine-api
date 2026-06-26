namespace Cbrain.DTOs.Frontend.Requests
{
    public sealed class CreateChatSessionRequest
    {
        public int OrganizationId { get; set; }
        public Guid? KnowledgeBaseId { get; set; }
        public string UserId { get; set; } = default!;
        public string? Title { get; set; }
    }
}
