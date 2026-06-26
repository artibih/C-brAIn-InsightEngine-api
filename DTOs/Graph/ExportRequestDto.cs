using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Graph
{
    public sealed class ExportRequestDto
    {
        [Required]
        [MinLength(1)]
        [MaxLength(2000)]
        [JsonPropertyName("node_ids")]
        public List<string> NodeIds { get; set; } = new();
    }
}
