using Cbrain.DTOs.Common;

namespace Cbrain.Application.Interfaces
{
    public interface IPreBuiltWorkflowService
    {
        Task<PreBuiltWorkflowDto> CreateAsync(
            int organizationId,
            CreatePreBuiltWorkflowRequest request,
            CancellationToken cancellationToken = default);

        Task<PreBuiltWorkflowDto> GetAsync(
            Guid id,
            int organizationId,
            CancellationToken cancellationToken = default);

        Task<PagedResult<PreBuiltWorkflowDto>> ListAsync(
            int organizationId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default);

        Task<PreBuiltWorkflowDto> UpdateAsync(
            Guid id,
            int organizationId,
            UpdatePreBuiltWorkflowRequest request,
            CancellationToken cancellationToken = default);

        Task<bool> DeleteAsync(
            Guid id,
            int organizationId,
            CancellationToken cancellationToken = default);
    }
}
