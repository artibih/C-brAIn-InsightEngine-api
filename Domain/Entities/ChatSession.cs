namespace Cbrain.Domain.Entities
{
    public class ChatSession
    {
        public Guid Id { get; set; }

        public string UserId { get; set; } = default!;
        public int OrganizationId { get; set; }

        public Guid? KnowledgeBaseId { get; set; }
        public Guid? ProjectId { get; set; }
        public string Mode { get; set; } = default!;
        public string? Title { get; set; }
        public List<string> DatasetPaths { get; set; } = new();
        public string LlmProvider { get; set; } = "openai";
        public string LlmModelKey { get; set; } = "azure-openai-gpt-4.1";
        public string? LlmDisplayName { get; set; } = "OpenAI GPT-4.1";

        public DateTime CreatedAt { get; set; }
        public DateTime LastActivityAt { get; set; }

        public bool IsDeleted { get; set; }
        public bool IsSaved { get; set; } = true;

        public KnowledgeBase KnowledgeBase { get; set; } = default!;
        public Project? Project { get; set; }
        public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
    }
}
