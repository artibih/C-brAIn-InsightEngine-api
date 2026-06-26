using System.Text;
using Cbrain.Application.Interfaces;
using Cbrain.DTOs.Common;

namespace Cbrain.Application.Services
{
    public sealed class SimpleSummaryProvider : ISummaryProvider
    {
        public Task<string> SummarizeSessionAsync(
            string? currentSummary,
            IReadOnlyList<SummaryMessageInput> messages,
            CancellationToken cancellationToken = default)
        {
            var sb = new StringBuilder();

            if (!string.IsNullOrWhiteSpace(currentSummary))
            {
                sb.AppendLine(currentSummary);
                sb.AppendLine();
            }

            foreach (var m in messages)
            {
                sb.AppendLine($"{m.Role}: {m.Content}");
            }

            return Task.FromResult(sb.ToString());
        }

        public Task<string> SummarizeUserAsync(
            string? currentSummary,
            IReadOnlyList<string> sessionSummaries,
            CancellationToken cancellationToken = default)
        {
            var sb = new StringBuilder();

            if (!string.IsNullOrWhiteSpace(currentSummary))
            {
                sb.AppendLine(currentSummary);
                sb.AppendLine();
            }

            foreach (var s in sessionSummaries)
            {
                sb.AppendLine(s);
                sb.AppendLine();
            }

            return Task.FromResult(sb.ToString());
        }
    }
}
