namespace Cbrain.Domain.Entities
{
    public sealed class UserPreference
    {
        public Guid Id { get; set; }

        public int OrganizationId { get; set; }
        public string UserId { get; set; } = default!;

        public bool PromptWritingAssistantEnabled { get; set; } = false; 
        public bool AutoSaveConversationsEnabled { get; set; } = false;  
        public bool ShowResponseTimesEnabled { get; set; } = false;    

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public bool IsDeleted { get; set; } = false;
    }
}
