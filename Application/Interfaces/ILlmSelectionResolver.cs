using Cbrain.Application.Config;
using Cbrain.DTOs.Common;
using Cbrain.DTOs.Frontend.Requests;

namespace Cbrain.Application.Interfaces
{
    public interface ILlmSelectionResolver
    {
        ResolvedLlmSelection ResolveForNewSession(string mode, LlmSelectionRequest? request);

        ResolvedLlmSelection ResolveForExistingSession(
            string mode,
            string? persistedProvider,
            string? persistedModelKey,
            string? persistedDisplayName,
            LlmSelectionRequest? request);

        LlmOptionsDto GetOptions();
    }
}
