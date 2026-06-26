using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Cbrain.Application.Interfaces;
using Cbrain.Domain.Entities;
using Cbrain.DTOs.Common;
using Cbrain.DTOs.Requests;
using Cbrain.Infrastructure.Persistence;

namespace Cbrain.Application.Services
{
    public sealed class FeedbackService : IFeedbackService
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<FeedbackService> _logger;

        public FeedbackService(ApplicationDbContext db, ILogger<FeedbackService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<FeedbackDto> SubmitFeedbackAsync(int organizationId, string userId, SubmitFeedbackRequest request, CancellationToken ct = default)
        {
            if (!Guid.TryParse(request.Id, out var feedbackId))
                throw new InvalidOperationException("Invalid feedback ID format.");

            if (!DateTime.TryParse(request.StartTime, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var startTime))
                throw new InvalidOperationException("Invalid StartTime format. Use ISO 8601.");

            if (!DateTime.TryParse(request.CompletionTime, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var completionTime))
                throw new InvalidOperationException("Invalid CompletionTime format. Use ISO 8601.");

            var entity = new Feedback
            {
                Id = feedbackId,
                OrganizationId = organizationId,
                UserId = userId,

                OutputsUnderstandable = request.OutputsUnderstandable,
                StatementsCorrect = request.StatementsCorrect,
                LogicSound = request.LogicSound,
                SourcesIdentifiable = request.SourcesIdentifiable,
                IncorrectClaims = request.IncorrectClaims,
                GoodReasoningExample = request.GoodReasoningExample,
                PoorReasoningExample = request.PoorReasoningExample,
                AdditionalInfoDesired = request.AdditionalInfoDesired,
                AdditionalTestingData = request.AdditionalTestingData,

                ToolFamiliarity = request.ToolFamiliarity,
                ToolStraightforward = request.ToolStraightforward,
                ExperienceStandout = request.ExperienceStandout,
                WouldUseAgain = request.WouldUseAgain,

                Email = request.Email,
                Name = request.Name,
                Affiliation = request.Affiliation,
                ToolComparison = request.ToolComparison,
                AdditionalFeatures = request.AdditionalFeatures,

                StartTime = startTime,
                CompletionTime = completionTime,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _db.Feedbacks.Add(entity);
            await _db.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Feedback {FeedbackId} submitted by user {UserId} in org {OrgId}",
                feedbackId, userId, organizationId);

            return ToDto(entity);
        }

        public async Task<FeedbackDto> GetFeedbackAsync(Guid id, int organizationId, CancellationToken ct = default)
        {
            var entity = await _db.Feedbacks
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id && x.OrganizationId == organizationId, ct);

            if (entity is null)
                throw new InvalidOperationException($"Feedback {id} not found.");

            return ToDto(entity);
        }

        public async Task<PagedResult<FeedbackDto>> ListFeedbackAsync(int organizationId, int pageNumber, int pageSize, CancellationToken ct = default)
        {
            var query = _db.Feedbacks
                .AsNoTracking()
                .Where(x => x.OrganizationId == organizationId)
                .OrderByDescending(x => x.CreatedAt);

            var totalCount = await query.CountAsync(ct);

            var items = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(x => ToDto(x))
                .ToListAsync(ct);

            return new PagedResult<FeedbackDto>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<PagedResult<FeedbackDto>> ListUserFeedbackAsync(int organizationId, string userId, int pageNumber, int pageSize, CancellationToken ct = default)
        {
            var query = _db.Feedbacks
                .AsNoTracking()
                .Where(x => x.OrganizationId == organizationId && x.UserId == userId)
                .OrderByDescending(x => x.CreatedAt);

            var totalCount = await query.CountAsync(ct);

            var items = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(x => ToDto(x))
                .ToListAsync(ct);

            return new PagedResult<FeedbackDto>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<PagedResult<FeedbackDto>> ListAllFeedbackAsync(int pageNumber, int pageSize, CancellationToken ct = default)
        {
            var query = _db.Feedbacks
                .AsNoTracking()
                .OrderByDescending(x => x.CreatedAt);

            var totalCount = await query.CountAsync(ct);

            var items = await query
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(x => ToDto(x))
                .ToListAsync(ct);

            return new PagedResult<FeedbackDto>
            {
                Items = items,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        private static FeedbackDto ToDto(Feedback e) => new()
        {
            Id = e.Id,
            OrganizationId = e.OrganizationId,
            UserId = e.UserId,

            OutputsUnderstandable = e.OutputsUnderstandable,
            StatementsCorrect = e.StatementsCorrect,
            LogicSound = e.LogicSound,
            SourcesIdentifiable = e.SourcesIdentifiable,
            IncorrectClaims = e.IncorrectClaims,
            GoodReasoningExample = e.GoodReasoningExample,
            PoorReasoningExample = e.PoorReasoningExample,
            AdditionalInfoDesired = e.AdditionalInfoDesired,
            AdditionalTestingData = e.AdditionalTestingData,

            ToolFamiliarity = e.ToolFamiliarity,
            ToolStraightforward = e.ToolStraightforward,
            ExperienceStandout = e.ExperienceStandout,
            WouldUseAgain = e.WouldUseAgain,

            Email = e.Email,
            Name = e.Name,
            Affiliation = e.Affiliation,
            ToolComparison = e.ToolComparison,
            AdditionalFeatures = e.AdditionalFeatures,

            StartTime = e.StartTime,
            CompletionTime = e.CompletionTime,
            CreatedAt = e.CreatedAt
        };
    }
}
