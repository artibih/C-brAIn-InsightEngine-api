using Cbrain.Application.Interfaces;
using Cbrain.DTOs.Common;
using Cbrain.DTOs.Python;
using Cbrain.DTOs.Python.Requests;
using Cbrain.Infrastructure.External.Python;

namespace Cbrain.Application.Services
{
    public sealed class PythonSummaryProvider : ISummaryProvider
    {
        private readonly PythonAiClient _pythonClient;

        public PythonSummaryProvider(PythonAiClient pythonClient)
        {
            _pythonClient = pythonClient;
        }

        public async Task<string> SummarizeSessionAsync(
            string? currentSummary,
            IReadOnlyList<SummaryMessageInput> messages,
            CancellationToken cancellationToken = default)
        {
            var request = new PythonSessionSummaryRequest
            {
                CurrentSummary = currentSummary,
                Messages = messages
                    .Select(m => new PythonChatMessageDto
                    {
                        Role = m.Role,
                        Content = m.Content
                    })
                    .ToArray()
            };

            return await _pythonClient.SummarizeSessionAsync(request, cancellationToken);
        }

        public async Task<string> SummarizeUserAsync(
            string? currentSummary,
            IReadOnlyList<string> sessionSummaries,
            CancellationToken cancellationToken = default)
        {
            var request = new PythonUserSummaryRequest
            {
                CurrentSummary = currentSummary,
                SessionSummaries = sessionSummaries.ToArray()
            };

            return await _pythonClient.SummarizeUserAsync(request, cancellationToken);
        }
    }
}
