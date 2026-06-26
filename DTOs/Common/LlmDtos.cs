namespace Cbrain.DTOs.Common
{
    public sealed class LlmOptionsDto
    {
        public string DefaultModelKey { get; init; } = "";
        public Dictionary<string, LlmModeDefaultDto> Modes { get; init; } = new();
        public IReadOnlyList<LlmModelOptionDto> Options { get; init; } = Array.Empty<LlmModelOptionDto>();
    }

    public sealed class LlmModeDefaultDto
    {
        public string DefaultModelKey { get; init; } = "";
    }

    public sealed class LlmModelOptionDto
    {
        public string Provider { get; init; } = "";
        public string ModelKey { get; init; } = "";
        public string DisplayName { get; init; } = "";
        public bool Enabled { get; init; }
        public bool IsDefault { get; init; }
        public bool RequiresDeployment { get; init; }
    }
}
