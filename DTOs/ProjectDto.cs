using System;

namespace Cbrain.DTOs
{
    public class ProjectDto
    {
        public Guid Id { get; set; }
        public int OrganizationId { get; set; }
        public string Name { get; set; } = default!;
        public string? Description { get; set; }

        public string? Color { get; set; }
        public string? Icon { get; set; }

        public DateTime CreatedAt { get; set; }
        public bool IsDeleted { get; set; }
    }
}