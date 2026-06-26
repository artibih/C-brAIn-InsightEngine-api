using Cbrain.DTOs.Frontend.Requests;

namespace Cbrain.Application.Interfaces
{
    public interface IUserPreferencesService
    {
        Task<UserPreferencesDto> GetAsync(int organizationId, string userId, CancellationToken ct = default);
        Task<UserPreferencesDto> UpdateAsync(int organizationId, string userId, UpdateUserPreferencesRequest request, CancellationToken ct = default);
    }
}
