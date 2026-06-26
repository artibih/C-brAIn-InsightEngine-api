using Cbrain.DTOs.Common;

namespace Cbrain.Application.Interfaces
{
    public interface IProjectService
    {
        Task<ProjectDto> CreateProjectAsync(int organizationId, string userId, CreateProjectRequest req, CancellationToken cancellationToken = default);
        Task<bool> DeleteProjectAsync(Guid id, int organizationId, string userId, CancellationToken cancellationToken = default);
        Task<ProjectDto> GetProjectAsync(Guid id, int organizationId, string userId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ProjectDto>> ListProjectsAsync(int organizationId, string userId, CancellationToken cancellationToken = default);
        Task<ProjectDto> UpdateProjectAsync(Guid id, int organizationId, string userId, UpdateProjectRequest req, CancellationToken cancellationToken = default);
        Task AddChatToProjectAsync(Guid projectId, Guid sessionId, int organizationId, string userId, CancellationToken cancellationToken = default);
        Task RemoveChatFromProjectAsync(Guid projectId, Guid sessionId, int organizationId, string userId, CancellationToken cancellationToken = default);
    }
}
