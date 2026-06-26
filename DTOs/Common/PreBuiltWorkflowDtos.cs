using System.ComponentModel.DataAnnotations;

namespace Cbrain.DTOs.Common
{
    public sealed class PreBuiltWorkflowDto
    {
        public Guid Id { get; init; }
        public int OrganizationId { get; init; }
        public string Question { get; init; } = string.Empty;
        public Guid? FileId { get; init; }
        public string? FilePath { get; init; }
        public string? Note { get; init; }
        public DateTime CreatedAt { get; init; }
        public DateTime UpdatedAt { get; init; }
    }

    public sealed class CreatePreBuiltWorkflowRequest
    {
        [Required, MaxLength(4000)]
        public string Question { get; set; } = string.Empty;

        public Guid? FileId { get; set; }

        [MaxLength(1000)]
        public string? FilePath { get; set; }

        [MaxLength(2000)]
        public string? Note { get; set; }
    }

    public sealed class UpdatePreBuiltWorkflowRequest
    {
        [MaxLength(4000)]
        public string? Question { get; set; }

        public Guid? FileId { get; set; }

        [MaxLength(1000)]
        public string? FilePath { get; set; }

        [MaxLength(2000)]
        public string? Note { get; set; }
    }
}
