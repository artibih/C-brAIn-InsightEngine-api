using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Requests
{
    public class PythonRefineQueryRequest
    {
        [JsonPropertyName("draft_query")]
        public string DraftQuery { get; set; } = string.Empty;
    }
}