using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Cbrain.Application.Config;
using Cbrain.Application.Helpers;
using Cbrain.Application.Interfaces;
using Cbrain.Domain.Entities;
using Cbrain.DTOs.Common;
using Cbrain.Infrastructure.Persistence;

namespace Cbrain.Application.Services
{
    public sealed class SummaryService : ISummaryService
    {
        private readonly ApplicationDbContext _db;
        private readonly ISummaryProvider _provider;
        private readonly SummaryOptions _options;
        private readonly ILogger<SummaryService> _logger;

        public SummaryService(
            ApplicationDbContext db,
            ISummaryProvider provider,
            IOptions<SummaryOptions> options,
            ILogger<SummaryService> logger)
        {
            _db = db;
            _provider = provider;
            _options = options.Value;
            _logger = logger;
        }

        public async Task UpdateSessionSummaryIfNeededAsync(
            Guid sessionId,
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            // Get unsummarized messages for this session
            var messages = await _db.ChatMessages
                .Where(m =>
                    m.SessionId == sessionId &&
                    !m.IsDeleted &&
                    !m.IsSummarized)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync(cancellationToken);

            if (messages.Count < _options.MessagesPerBatch)
            {
                // Not enough new messages yet – do nothing
                _logger.LogTrace("Not enough messages to summarize for session {SessionId} (count: {Count})",sessionId, messages.Count);
                return;
            }

            _logger.LogInformation(
                "Summarizing {Count} messages for session {SessionId}",
                messages.Count, sessionId);

            var sessionSummary = await _db.ChatSessionSummaries
                .FirstOrDefaultAsync(
                    s => s.SessionId == sessionId && !s.IsDeleted,
                    cancellationToken);

            var currentSummaryText = sessionSummary?.SummaryText;

            var inputs = messages
                .Select(m => new SummaryMessageInput
                {
                    Role = m.Role,
                    Content = ChatContentHelper.StripMetadataPrefix(m.Content)
                })
                .ToList();

            var newSummaryText = await _provider.SummarizeSessionAsync(
                currentSummaryText,
                inputs,
                cancellationToken);

            if (sessionSummary is null)
            {
                sessionSummary = new ChatSessionSummary
                {
                    Id = Guid.NewGuid(),
                    SessionId = sessionId,
                    OrganizationId = organizationId,
                    UserId = userId,
                    SummaryText = newSummaryText,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                _db.ChatSessionSummaries.Add(sessionSummary);
            }
            else
            {
                sessionSummary.SummaryText = newSummaryText;
                sessionSummary.UpdatedAt = DateTime.UtcNow;
            }

            // Mark messages as summarized
            foreach (var m in messages)
            {
                m.IsSummarized = true;
            }

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save summarized messages for session {SessionId}", sessionId);
                throw;
            }

        }

        public async Task UpdateUserSummaryAsync(
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var sessionSummaries = await _db.ChatSessionSummaries
                .Where(s =>
                    s.OrganizationId == organizationId &&
                    s.UserId == userId &&
                    !s.IsDeleted)
                .OrderBy(s => s.CreatedAt)
                .ToListAsync(cancellationToken);

            if (sessionSummaries.Count == 0)
            {
                _logger.LogDebug("No session summaries found for user {UserId} in org {OrgId}", userId, organizationId);
                return;
            }

            _logger.LogDebug(
                "Building user summary for {UserId} using {Count} session summaries",userId, sessionSummaries.Count);

            var userSummary = await _db.UserSummaries
                .FirstOrDefaultAsync(
                    u => u.OrganizationId == organizationId &&
                         u.UserId == userId &&
                         !u.IsDeleted,
                    cancellationToken);

            var currentText = userSummary?.SummaryText;

            var newText = await _provider.SummarizeUserAsync(
                currentText,
                sessionSummaries.Select(s => s.SummaryText).ToList(),
                cancellationToken);

            if (userSummary is null)
            {
                userSummary = new UserSummary
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = organizationId,
                    UserId = userId,
                    SummaryText = newText,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                _db.UserSummaries.Add(userSummary);
            }
            else
            {
                userSummary.SummaryText = newText;
                userSummary.UpdatedAt = DateTime.UtcNow;
            }

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save user summary for user {UserId} in org {OrgId}", userId, organizationId);
                throw;
            }

            _logger.LogInformation(
                "Updated global summary for user {UserId} in org {OrgId}",
                userId, organizationId);
        }
    }
}
