using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Graph
{
    public sealed class NodeBatchRequestDto
    {
        [Required]
        [MinLength(1)]
        [MaxLength(500)]
        [JsonPropertyName("ids")]
        public List<string> Ids { get; set; } = new();
    }
}
