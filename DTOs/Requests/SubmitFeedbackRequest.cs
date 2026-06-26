using System.ComponentModel.DataAnnotations;

namespace Cbrain.DTOs.Requests
{
    public sealed class SubmitFeedbackRequest
    {
        [Required]
        public string Id { get; set; } = default!;

        // Section 1 — System Outputs
        [Range(1, 5)]
        public int? OutputsUnderstandable { get; set; }

        [Range(1, 5)]
        public int? StatementsCorrect { get; set; }

        [Range(1, 5)]
        public int? LogicSound { get; set; }

        [Range(1, 5)]
        public int? SourcesIdentifiable { get; set; }

        public string? IncorrectClaims { get; set; }
        public string? GoodReasoningExample { get; set; }
        public string? PoorReasoningExample { get; set; }
        public string? AdditionalInfoDesired { get; set; }
        public string? AdditionalTestingData { get; set; }

        // Section 2 — User Interface
        [RegularExpression("^(not_familiar|somewhat|familiar|very_familiar|expert)$",
            ErrorMessage = "ToolFamiliarity must be one of: not_familiar, somewhat, familiar, very_familiar, expert.")]
        public string? ToolFamiliarity { get; set; }

        [Range(1, 5)]
        public int? ToolStraightforward { get; set; }

        public string? ExperienceStandout { get; set; }

        [Range(1, 5)]
        public int? WouldUseAgain { get; set; }

        // Section 3 — User Context
        [Required, EmailAddress]
        public string Email { get; set; } = default!;

        [Required]
        public string Name { get; set; } = default!;

        public string? Affiliation { get; set; }
        public string? ToolComparison { get; set; }
        public string? AdditionalFeatures { get; set; }

        // Section 4 — Tracking
        [Required]
        public string StartTime { get; set; } = default!;

        [Required]
        public string CompletionTime { get; set; } = default!;
    }
}
