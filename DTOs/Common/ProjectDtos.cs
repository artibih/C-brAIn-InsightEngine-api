using System.ComponentModel.DataAnnotations;

namespace Cbrain.DTOs.Common
{
    public sealed class ProjectDto
    {
        public Guid Id { get; init; }
        public int OrganizationId { get; init; }
        public string UserId { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public string? Color { get; set; }
        public string? Icon { get; set; }
        public DateTime CreatedAt { get; init; }
    }

    public sealed class CreateProjectRequest
    {
        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string? Description { get; set; }

        [MaxLength(100)]
        public string? Color { get; set; }

        [MaxLength(100)]
        public string? Icon { get; set; }
    }

    public sealed class UpdateProjectRequest
    {
        public string? Name { get; set; }
        public string? Description { get; set; }
        public string? Color { get; set; }
        public string? Icon { get; set; }
    }
}
