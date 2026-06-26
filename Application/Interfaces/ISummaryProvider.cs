using Cbrain.DTOs.Common;

namespace Cbrain.Application.Interfaces
{
    public interface ISummaryProvider
    {
        Task<string> SummarizeSessionAsync(
            string? currentSummary,
            IReadOnlyList<SummaryMessageInput> messages,
            CancellationToken cancellationToken = default);

        Task<string> SummarizeUserAsync(
            string? currentSummary,
            IReadOnlyList<string> sessionSummaries,
            CancellationToken cancellationToken = default);
    }
}
