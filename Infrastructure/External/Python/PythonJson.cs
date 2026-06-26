using System.Text.Json;

namespace Cbrain.Infrastructure.External.Python
{
    public static class PythonJson
    {
        public static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }
}
