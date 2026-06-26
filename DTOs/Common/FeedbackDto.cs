namespace Cbrain.DTOs.Common
{
    public sealed class FeedbackDto
    {
        public Guid Id { get; init; }
        public int OrganizationId { get; init; }
        public string UserId { get; init; } = default!;

        // Section 1 — System Outputs
        public int? OutputsUnderstandable { get; init; }
        public int? StatementsCorrect { get; init; }
        public int? LogicSound { get; init; }
        public int? SourcesIdentifiable { get; init; }
        public string? IncorrectClaims { get; init; }
        public string? GoodReasoningExample { get; init; }
        public string? PoorReasoningExample { get; init; }
        public string? AdditionalInfoDesired { get; init; }
        public string? AdditionalTestingData { get; init; }

        // Section 2 — User Interface
        public string? ToolFamiliarity { get; init; }
        public int? ToolStraightforward { get; init; }
        public string? ExperienceStandout { get; init; }
        public int? WouldUseAgain { get; init; }

        // Section 3 — User Context
        public string? Email { get; init; }
        public string? Name { get; init; }
        public string? Affiliation { get; init; }
        public string? ToolComparison { get; init; }
        public string? AdditionalFeatures { get; init; }

        // Section 4 — Tracking
        public DateTime StartTime { get; init; }
        public DateTime CompletionTime { get; init; }
        public DateTime CreatedAt { get; init; }
    }
}
