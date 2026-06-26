namespace Cbrain.DTOs.Frontend.Requests
{
    public sealed class LlmSelectionRequest
    {
        public string? Provider { get; set; }
        public string? ModelKey { get; set; }
    }
}
