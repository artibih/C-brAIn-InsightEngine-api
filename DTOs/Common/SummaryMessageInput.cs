namespace Cbrain.DTOs.Common
{
    public sealed class SummaryMessageInput
    {
        public string Role { get; set; } = default!;   // "user" / "assistant"
        public string Content { get; set; } = string.Empty;
    }
}
