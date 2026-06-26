namespace Cbrain.DTOs.Common
{
    public sealed class PromptSuggestionDto
    {
        public string Type { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Severity { get; set; } = string.Empty;
    }
}
