using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Responses
{
    public class PythonRefineQueryResponse
    {
        [JsonPropertyName("suggestion")]
        public string Suggestion { get; set; } = string.Empty;
    }
}