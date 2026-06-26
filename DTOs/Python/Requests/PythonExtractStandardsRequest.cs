using System.Text.Json.Serialization;

namespace Cbrain.DTOs.Python.Requests
{
    public sealed class PythonExtractStandardsRequest
    {
        [JsonPropertyName("blobUrl")]
        public string BlobUrl { get; set; } = string.Empty;

        [JsonPropertyName("orgID")]
        public string OrgID { get; set; } = string.Empty;

        [JsonPropertyName("userID")]
        public string? UserID { get; set; }
    }
}
