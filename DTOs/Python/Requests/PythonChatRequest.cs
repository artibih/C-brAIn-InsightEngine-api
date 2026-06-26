using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Requests
{
    public sealed class PythonChatRequest
    {
        [JsonPropertyName("userID")]
        public string UserID { get; set; } = string.Empty;

        [JsonPropertyName("organizationID")]
        public string OrganizationID { get; set; } = string.Empty;

        [JsonPropertyName("knowledgeBaseID")]
        public string KnowledgeBaseID { get; set; } = string.Empty;

        [JsonPropertyName("mode")]
        public string? Mode { get; set; }

        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;

        [JsonPropertyName("previousConversations")]
        public string PreviousConversations { get; set; } = string.Empty;

        [JsonPropertyName("currentConversation")]
        public List<PythonConversationTurnDto> CurrentConversation { get; set; }
            = new();

        [JsonPropertyName("attachments")]
        public List<string> Attachments { get; set; } = new();
    }
}
