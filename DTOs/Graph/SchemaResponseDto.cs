using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Graph
{
    public sealed class SchemaResponseDto
    {
        [JsonPropertyName("labels")]
        public List<string> Labels { get; set; } = new();

        [JsonPropertyName("relationship_types")]
        public List<string> RelationshipTypes { get; set; } = new();

        [JsonPropertyName("ontology_relationship_types")]
        public List<string> OntologyRelationshipTypes { get; set; } = new();

        [JsonPropertyName("searchable_labels")]
        public List<string> SearchableLabels { get; set; } = new();

        [JsonPropertyName("label_display_fields")]
        public Dictionary<string, string> LabelDisplayFields { get; set; } = new();
    }
}
