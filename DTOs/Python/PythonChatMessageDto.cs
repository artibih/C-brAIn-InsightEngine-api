using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python
{
    public sealed class PythonChatMessageDto
    {
        [JsonPropertyName("role")]
        public string Role { get; set; } = default!;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;
    }
}
