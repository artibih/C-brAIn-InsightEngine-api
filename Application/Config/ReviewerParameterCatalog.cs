using Cbrain.DTOs.Common;
using Cbrain.DTOs.Frontend.Requests;
using Cbrain.DTOs.Python.Requests;

namespace Cbrain.Application.Config
{
    public static class ReviewerParameterCatalog
    {
        public const string DefaultTone = "neutral";
        public const string DefaultDepth = "detailed";
        public const string DefaultPersona = "scientific_rigor_focus";

        private static readonly IReadOnlyList<ReviewerParameterOptionDto> ToneOptions =
        [
            new()
            {
                Value = "constructive",
                Label = "Constructive",
                Effect = "Actionable and improvement-oriented while remaining evidence-based."
            },
            new()
            {
                Value = "critical",
                Label = "Critical",
                Effect = "Stricter risk surfacing with lower tolerance for unsupported claims."
            },
            new()
            {
                Value = DefaultTone,
                Label = "Neutral",
                Effect = "Balanced, objective, and evidence-first."
            }
        ];

        private static readonly IReadOnlyList<ReviewerParameterOptionDto> DepthOptions =
        [
            new()
            {
                Value = "summary",
                Label = "Summary",
                Effect = "Concise output that keeps decisive concerns and recommendation rationale."
            },
            new()
            {
                Value = DefaultDepth,
                Label = "Detailed",
                Effect = "Current-style reviewer depth with concrete strengths, weaknesses, and risks."
            },
            new()
            {
                Value = "comprehensive",
                Label = "Comprehensive",
                Effect = "Richer reasoning within the same reviewer workflow and retrieval limits."
            }
        ];

        private static readonly IReadOnlyList<ReviewerParameterOptionDto> PersonaOptions =
        [
            new()
            {
                Value = "editorial_focus",
                Label = "Editorial Focus",
                Effect = "Prioritizes novelty, clarity, structure, audience fit, and publication suitability."
            },
            new()
            {
                Value = "methodological_focus",
                Label = "Methodological Focus",
                Effect = "Prioritizes study design, statistics, reproducibility, data quality, and validity."
            },
            new()
            {
                Value = DefaultPersona,
                Label = "Scientific Rigor Focus",
                Effect = "Prioritizes scientific correctness, evidence grounding, and unsupported or contradicted claims."
            }
        ];

        public static ReviewerParameterOptionsDto GetOptions()
            => new()
            {
                Defaults = new ReviewerParameterDefaultsDto
                {
                    Tone = DefaultTone,
                    Depth = DefaultDepth,
                    Persona = DefaultPersona
                },
                ToneOptions = ToneOptions,
                DepthOptions = DepthOptions,
                PersonaOptions = PersonaOptions
            };

        public static ReviewerParameterSettingsDto Resolve(ReviewerParameterSettingsRequest? requested)
            => new()
            {
                Tone = NormalizeOption(
                    requested?.Tone,
                    DefaultTone,
                    ToneOptions,
                    "review tone"),
                Depth = NormalizeOption(
                    requested?.Depth,
                    DefaultDepth,
                    DepthOptions,
                    "review depth"),
                Persona = NormalizeOption(
                    requested?.Persona,
                    DefaultPersona,
                    PersonaOptions,
                    "reviewer persona")
            };

        private static string NormalizeOption(
            string? raw,
            string defaultValue,
            IReadOnlyList<ReviewerParameterOptionDto> options,
            string optionName)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return defaultValue;

            var normalized = raw.Trim().ToLowerInvariant();

            if (options.Any(x => string.Equals(x.Value, normalized, StringComparison.OrdinalIgnoreCase)))
                return normalized;

            var allowed = string.Join(", ", options.Select(x => x.Value));
            throw new InvalidOperationException($"Unsupported {optionName}: {raw}. Allowed values: {allowed}.");
        }
    }
}
