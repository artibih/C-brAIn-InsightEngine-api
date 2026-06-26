namespace Cbrain.DTOs.Frontend.Requests
{
    public sealed class UpdateUserPreferencesRequest
    {
        public bool AutoSaveConversationsEnabled { get; set; }
        public bool ShowResponseTimesEnabled { get; set; }

        public bool PromptWritingAssistantEnabled { get; set; } = false;
    }
}
