using Microsoft.EntityFrameworkCore;
using Cbrain.Application.Interfaces;
using Cbrain.Domain.Entities;
using Cbrain.DTOs.Frontend.Requests;
using Cbrain.Infrastructure.Persistence;

namespace Cbrain.Application.Services
{
    public sealed class UserPreferencesService : IUserPreferencesService
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<UserPreferencesService> _logger;

        public UserPreferencesService(ApplicationDbContext db, ILogger<UserPreferencesService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<UserPreferencesDto> GetAsync(int organizationId, string userId, CancellationToken ct = default)
        {
            var pref = await _db.UserPreferences
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.OrganizationId == organizationId && x.UserId == userId, ct);

            // default false if not found
            if (pref is null)
            {
                _logger.LogDebug("No preferences found for org {OrgId}, user {UserId} — returning defaults", organizationId, userId);
                return new UserPreferencesDto
                {
                    PromptWritingAssistantEnabled = false,
                    AutoSaveConversationsEnabled = false,
                    ShowResponseTimesEnabled = false
                };
            }

            return new UserPreferencesDto
            {
                PromptWritingAssistantEnabled = false, 
                AutoSaveConversationsEnabled = pref.AutoSaveConversationsEnabled,
                ShowResponseTimesEnabled = pref.ShowResponseTimesEnabled
            };
        }

        public async Task<UserPreferencesDto> UpdateAsync(int organizationId, string userId, UpdateUserPreferencesRequest request, CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;

            var pref = await _db.UserPreferences
                .FirstOrDefaultAsync(x => x.OrganizationId == organizationId && x.UserId == userId, ct);

            if (pref is null)
            {
                pref = new UserPreference
                {
                    Id = Guid.NewGuid(),
                    OrganizationId = organizationId,
                    UserId = userId,
                    CreatedAt = now,
                    UpdatedAt = now,
                    IsDeleted = false
                };

                _db.UserPreferences.Add(pref);
            }

            pref.PromptWritingAssistantEnabled = false;
            pref.AutoSaveConversationsEnabled = request.AutoSaveConversationsEnabled;
            pref.ShowResponseTimesEnabled = request.ShowResponseTimesEnabled;
            pref.UpdatedAt = now;

            await _db.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Updated preferences for org {OrgId}, user {UserId} — AutoSave={AutoSave}, ShowTimes={ShowTimes}",
                organizationId, userId, pref.AutoSaveConversationsEnabled, pref.ShowResponseTimesEnabled);

            return new UserPreferencesDto
            {
                PromptWritingAssistantEnabled = false,
                AutoSaveConversationsEnabled = pref.AutoSaveConversationsEnabled,
                ShowResponseTimesEnabled = pref.ShowResponseTimesEnabled
            };
        }
    }
}
