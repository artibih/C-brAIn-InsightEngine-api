using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Responses
{
    public class PythonChatResponse
    {
        [JsonPropertyName("assistant_message")]
        public string AssistantMessage { get; set; } = string.Empty;
    }
}
