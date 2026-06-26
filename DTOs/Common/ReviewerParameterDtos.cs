namespace Cbrain.DTOs.Common
{
    public sealed class ReviewerParameterOptionsDto
    {
        public ReviewerParameterDefaultsDto Defaults { get; init; } = new();
        public IReadOnlyList<ReviewerParameterOptionDto> ToneOptions { get; init; } = Array.Empty<ReviewerParameterOptionDto>();
        public IReadOnlyList<ReviewerParameterOptionDto> DepthOptions { get; init; } = Array.Empty<ReviewerParameterOptionDto>();
        public IReadOnlyList<ReviewerParameterOptionDto> PersonaOptions { get; init; } = Array.Empty<ReviewerParameterOptionDto>();
    }

    public sealed class ReviewerParameterDefaultsDto
    {
        public string Tone { get; init; } = "";
        public string Depth { get; init; } = "";
        public string Persona { get; init; } = "";
    }

    public sealed class ReviewerParameterOptionDto
    {
        public string Value { get; init; } = "";
        public string Label { get; init; } = "";
        public string Effect { get; init; } = "";
    }
}
