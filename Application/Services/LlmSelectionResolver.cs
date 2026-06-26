using Cbrain.Application.Config;
using Cbrain.Application.Interfaces;
using Cbrain.DTOs.Common;
using Cbrain.DTOs.Frontend.Requests;
using Microsoft.Extensions.Options;

namespace Cbrain.Application.Services
{
    public sealed class LlmSelectionResolver : ILlmSelectionResolver
    {
        private readonly LlmOptions _options;

        public LlmSelectionResolver(IOptions<LlmOptions> options)
        {
            _options = options.Value;
        }

        public ResolvedLlmSelection ResolveForNewSession(string mode, LlmSelectionRequest? request)
            => ResolveRequestedOrDefault(mode, request);

        public ResolvedLlmSelection ResolveForExistingSession(
            string mode,
            string? persistedProvider,
            string? persistedModelKey,
            string? persistedDisplayName,
            LlmSelectionRequest? request)
        {
            var persisted = ResolvePersisted(mode, persistedProvider, persistedModelKey, persistedDisplayName);

            if (!HasSelection(request))
                return persisted;

            var requested = ResolveRequestedOrDefault(mode, request);
            if (!string.Equals(requested.Provider, persisted.Provider, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(requested.ModelKey, persisted.ModelKey, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Cannot change the LLM model for an existing chat session.");
            }

            return persisted;
        }

        public LlmOptionsDto GetOptions()
        {
            var defaultModelKey = NormalizeKey(_options.DefaultModelKey, LlmOptions.DefaultModelKeyValue);

            return new LlmOptionsDto
            {
                DefaultModelKey = defaultModelKey,
                Modes = GetModeDefaults()
                    .ToDictionary(
                        x => x.Key,
                        x => new LlmModeDefaultDto { DefaultModelKey = x.Value },
                        StringComparer.OrdinalIgnoreCase),
                Options = GetCatalog()
                    .Select(x => new LlmModelOptionDto
                    {
                        Provider = x.Provider,
                        ModelKey = x.ModelKey,
                        DisplayName = x.DisplayName,
                        Enabled = x.Enabled,
                        RequiresDeployment = x.RequiresDeployment,
                        IsDefault = string.Equals(x.ModelKey, defaultModelKey, StringComparison.OrdinalIgnoreCase)
                    })
                    .ToList()
            };
        }

        private ResolvedLlmSelection ResolveRequestedOrDefault(string mode, LlmSelectionRequest? request)
        {
            string modelKey;

            if (!HasSelection(request))
            {
                modelKey = GetModeDefaultModelKey(mode);
            }
            else
            {
                if (string.IsNullOrWhiteSpace(request!.ModelKey))
                    throw new InvalidOperationException("LLM modelKey is required when llmSelection is provided.");

                modelKey = request.ModelKey.Trim();
            }

            var option = FindEnabledOption(modelKey);

            if (!string.IsNullOrWhiteSpace(request?.Provider) &&
                !string.Equals(request.Provider.Trim(), option.Provider, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("LLM provider does not match the selected modelKey.");
            }

            return ToResolved(mode, option);
        }

        private ResolvedLlmSelection ResolvePersisted(
            string mode,
            string? persistedProvider,
            string? persistedModelKey,
            string? persistedDisplayName)
        {
            var modelKey = NormalizeKey(persistedModelKey, GetModeDefaultModelKey(mode));
            var option = FindEnabledOption(modelKey);

            if (!string.IsNullOrWhiteSpace(persistedProvider) &&
                !string.Equals(persistedProvider.Trim(), option.Provider, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Persisted LLM provider does not match the persisted modelKey.");
            }

            return new ResolvedLlmSelection
            {
                Mode = mode,
                Provider = option.Provider,
                ModelKey = option.ModelKey,
                DisplayName = string.IsNullOrWhiteSpace(persistedDisplayName)
                    ? option.DisplayName
                    : persistedDisplayName.Trim()
            };
        }

        private string GetModeDefaultModelKey(string mode)
        {
            if (string.IsNullOrWhiteSpace(mode))
                throw new InvalidOperationException("Conversation mode is required for LLM selection.");

            var defaults = GetModeDefaults();
            if (defaults.TryGetValue(mode.Trim(), out var modelKey) && !string.IsNullOrWhiteSpace(modelKey))
                return modelKey;

            return NormalizeKey(_options.DefaultModelKey, LlmOptions.DefaultModelKeyValue);
        }

        private IReadOnlyDictionary<string, string> GetModeDefaults()
        {
            var defaults = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["rag"] = LlmOptions.DefaultModelKeyValue,
                ["chat"] = LlmOptions.DefaultModelKeyValue,
                ["reviewer"] = LlmOptions.DefaultModelKeyValue
            };

            foreach (var entry in _options.Modes)
            {
                if (!string.IsNullOrWhiteSpace(entry.Key) && !string.IsNullOrWhiteSpace(entry.Value))
                    defaults[entry.Key.Trim()] = entry.Value.Trim();
            }

            return defaults;
        }

        private LlmModelOption FindEnabledOption(string modelKey)
        {
            var option = GetCatalog()
                .FirstOrDefault(x => string.Equals(x.ModelKey, modelKey, StringComparison.OrdinalIgnoreCase));

            if (option is null)
                throw new InvalidOperationException($"Unsupported LLM modelKey: {modelKey}");

            if (!option.Enabled)
                throw new InvalidOperationException($"LLM model is disabled: {modelKey}");

            return option;
        }

        private IReadOnlyList<LlmModelOption> GetCatalog()
        {
            if (_options.Options.Count > 0)
                return _options.Options;

            return new LlmOptions().Options;
        }

        private static ResolvedLlmSelection ToResolved(string mode, LlmModelOption option)
            => new()
            {
                Mode = mode,
                Provider = option.Provider,
                ModelKey = option.ModelKey,
                DisplayName = option.DisplayName
            };

        private static bool HasSelection(LlmSelectionRequest? request)
            => request is not null &&
               (!string.IsNullOrWhiteSpace(request.Provider) ||
                !string.IsNullOrWhiteSpace(request.ModelKey));

        private static string NormalizeKey(string? value, string fallback)
            => string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }
}
