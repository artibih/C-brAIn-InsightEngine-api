namespace Cbrain.DTOs.Frontend.Requests
{
    public sealed class AnalyzePromptRequest
    {
        public string Prompt { get; set; } = string.Empty;

        public bool Enabled { get; set; } = true;
    }
}
