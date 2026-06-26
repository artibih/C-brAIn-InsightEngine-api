using Cbrain.DTOs.Common;
using Cbrain.DTOs.Requests;

namespace Cbrain.Application.Interfaces
{
    public interface IFeedbackService
    {
        Task<FeedbackDto> SubmitFeedbackAsync(int organizationId, string userId, SubmitFeedbackRequest request, CancellationToken ct = default);
        Task<FeedbackDto> GetFeedbackAsync(Guid id, int organizationId, CancellationToken ct = default);
        Task<PagedResult<FeedbackDto>> ListFeedbackAsync(int organizationId, int pageNumber, int pageSize, CancellationToken ct = default);
        Task<PagedResult<FeedbackDto>> ListUserFeedbackAsync(int organizationId, string userId, int pageNumber, int pageSize, CancellationToken ct = default);
        Task<PagedResult<FeedbackDto>> ListAllFeedbackAsync(int pageNumber, int pageSize, CancellationToken ct = default);
    }
}
