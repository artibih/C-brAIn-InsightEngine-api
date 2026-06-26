namespace Cbrain.Domain.Entities
{
    public sealed class Feedback
    {
        public Guid Id { get; set; }

        public int OrganizationId { get; set; }
        public string UserId { get; set; } = default!;

        // Section 1 — System Outputs (Scientific Quality & Reliability)
        public int? OutputsUnderstandable { get; set; }
        public int? StatementsCorrect { get; set; }
        public int? LogicSound { get; set; }
        public int? SourcesIdentifiable { get; set; }
        public string? IncorrectClaims { get; set; }
        public string? GoodReasoningExample { get; set; }
        public string? PoorReasoningExample { get; set; }
        public string? AdditionalInfoDesired { get; set; }
        public string? AdditionalTestingData { get; set; }

        // Section 2 — User Interface (Usability & Experience)
        public string? ToolFamiliarity { get; set; }
        public int? ToolStraightforward { get; set; }
        public string? ExperienceStandout { get; set; }
        public int? WouldUseAgain { get; set; }

        // Section 3 — User Context
        public string? Email { get; set; }
        public string? Name { get; set; }
        public string? Affiliation { get; set; }
        public string? ToolComparison { get; set; }
        public string? AdditionalFeatures { get; set; }

        // Section 4 — Tracking & Traceability
        public DateTime StartTime { get; set; }
        public DateTime CompletionTime { get; set; }

        public DateTime CreatedAt { get; set; }
        public bool IsDeleted { get; set; } = false;
    }
}
