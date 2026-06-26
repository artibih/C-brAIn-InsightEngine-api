using Cbrain.DTOs.Python.Requests;

namespace Cbrain.Application.Config
{
    public sealed class LlmOptions
    {
        public const string DefaultProvider = "openai";
        public const string DefaultModelKeyValue = "azure-openai-gpt-4.1";
        public const string DefaultDisplayName = "OpenAI GPT-4.1";

        public string DefaultModelKey { get; set; } = DefaultModelKeyValue;

        public Dictionary<string, string> Modes { get; set; } = new(StringComparer.OrdinalIgnoreCase)
        {
            ["rag"] = DefaultModelKeyValue,
            ["chat"] = DefaultModelKeyValue,
            ["reviewer"] = DefaultModelKeyValue
        };

        public List<LlmModelOption> Options { get; set; } =
        [
            new()
            {
                Provider = DefaultProvider,
                ModelKey = DefaultModelKeyValue,
                DisplayName = DefaultDisplayName,
                Enabled = true,
                RequiresDeployment = false
            },
            new()
            {
                Provider = "mistral",
                ModelKey = "Mistral-Large-3",
                DisplayName = "Mistral Large 3",
                Enabled = true,
                RequiresDeployment = false
            },
            new()
            {
                Provider = "llama",
                ModelKey = "Llama-4-Maverick-17B-128E-Instruct-FP8",
                DisplayName = "Llama 4 Maverick 17B 128E Instruct FP8",
                Enabled = true,
                RequiresDeployment = false
            },
            new()
            {
                Provider = "deepseek",
                ModelKey = "DeepSeek-V4-Pro",
                DisplayName = "DeepSeek V4 Pro",
                Enabled = true,
                RequiresDeployment = false
            }
        ];
    }

    public sealed class LlmModelOption
    {
        public string Provider { get; set; } = "";
        public string ModelKey { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public bool Enabled { get; set; }
        public bool RequiresDeployment { get; set; }
    }

    public sealed class ResolvedLlmSelection
    {
        public required string Mode { get; init; }
        public required string Provider { get; init; }
        public required string ModelKey { get; init; }
        public required string DisplayName { get; init; }

        public PythonLlmSelectionDto ToPythonDto()
            => new()
            {
                Provider = Provider,
                ModelKey = ModelKey
            };
    }
}
