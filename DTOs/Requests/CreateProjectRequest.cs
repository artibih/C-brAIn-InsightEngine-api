using System;

namespace Cbrain.DTOs.Requests
{
    public class CreateProjectRequest
    {
        public string Name { get; set; } = default!;
        public string? Description { get; set; }
        public string? Color { get; set; }
        public string? Icon { get; set; }
    }
}