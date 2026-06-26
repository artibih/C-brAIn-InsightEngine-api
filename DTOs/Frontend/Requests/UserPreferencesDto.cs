namespace Cbrain.DTOs.Frontend.Requests
{
    public sealed class UserPreferencesDto
    {
        public bool PromptWritingAssistantEnabled { get; set; } = false;
        public bool AutoSaveConversationsEnabled { get; set; } = false;
        public bool ShowResponseTimesEnabled { get; set; } = false;
    }
}
