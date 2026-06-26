using Cbrain.Application.Interfaces;
using Cbrain.DTOs.Common;
using Cbrain.Infrastructure.Persistence;
using Cbrain.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Cbrain.Application.Services
{
    public class ProjectService : IProjectService
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<ProjectService> _logger;

        public ProjectService(ApplicationDbContext db, ILogger<ProjectService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<ProjectDto> CreateProjectAsync(
            int organizationId,
            string userId,
            CreateProjectRequest req,
            CancellationToken cancellationToken = default)
        {
            if (req is null)
                throw new ArgumentNullException(nameof(req));

            if (string.IsNullOrWhiteSpace(req.Name))
                throw new InvalidOperationException("Project name is required.");

            var now = DateTime.UtcNow;

            var project = new Project
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                UserId = userId,
                Name = req.Name.Trim(),
                Description = req.Description?.Trim(),
                Color = req.Color?.Trim(),
                Icon = req.Icon?.Trim(),
                CreatedAt = now,
                IsDeleted = false
            };

            _db.Projects.Add(project);
            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Created project {ProjectId} for org {OrgId} by user {UserId}", project.Id, organizationId, userId);

            return ToDto(project);
        }

        public async Task<bool> DeleteProjectAsync(
            Guid id,
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var project = await _db.Projects
                .FirstOrDefaultAsync(
                    p => p.Id == id &&
                         p.OrganizationId == organizationId &&
                         p.UserId == userId &&
                         !p.IsDeleted,
                    cancellationToken);

            if (project is null)
            {
                _logger.LogWarning("Project {ProjectId} not found or access denied for org {OrgId}, user {UserId}", id, organizationId, userId);
                return false;
            }

            await _db.ChatSessions
                .Where(s => s.OrganizationId == organizationId &&
                            s.UserId == userId &&
                            s.ProjectId == id)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(x => x.ProjectId, (Guid?)null),
                    cancellationToken);

            project.IsDeleted = true;
            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Deleted project {ProjectId} for org {OrgId} by user {UserId}", id, organizationId, userId);
            return true;
        }

        public async Task<ProjectDto> GetProjectAsync(
            Guid id,
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var project = await _db.Projects
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.Id == id &&
                         p.OrganizationId == organizationId &&
                         p.UserId == userId &&
                         !p.IsDeleted,
                    cancellationToken);

            if (project is null)
                throw new InvalidOperationException("Project not found or access denied.");

            return ToDto(project);
        }

        public async Task<IReadOnlyList<ProjectDto>> ListProjectsAsync(
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var items = await _db.Projects
                .AsNoTracking()
                .Where(p => p.OrganizationId == organizationId &&
                            p.UserId == userId &&
                            !p.IsDeleted)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync(cancellationToken);

            return items.Select(ToDto).ToList();
        }

        public async Task<ProjectDto> UpdateProjectAsync(
            Guid id,
            int organizationId,
            string userId,
            UpdateProjectRequest req,
            CancellationToken cancellationToken = default)
        {
            if (req is null)
                throw new ArgumentNullException(nameof(req));

            var project = await _db.Projects
                .FirstOrDefaultAsync(
                    p => p.Id == id &&
                         p.OrganizationId == organizationId &&
                         p.UserId == userId &&
                         !p.IsDeleted,
                    cancellationToken);

            if (project is null)
                throw new InvalidOperationException("Project not found or access denied.");

            if (!string.IsNullOrWhiteSpace(req.Name))
                project.Name = req.Name.Trim();

            if (req.Description is not null)
                project.Description = req.Description.Trim();

            if (req.Color is not null)
                project.Color = req.Color.Trim();

            if (req.Icon is not null)
                project.Icon = req.Icon.Trim();

            await _db.SaveChangesAsync(cancellationToken);

            return ToDto(project);
        }

        public async Task AddChatToProjectAsync(
            Guid projectId,
            Guid sessionId,
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var project = await _db.Projects
                .FirstOrDefaultAsync(
                    p => p.Id == projectId &&
                         p.OrganizationId == organizationId &&
                         p.UserId == userId &&
                         !p.IsDeleted,
                    cancellationToken);

            if (project is null)
                throw new InvalidOperationException("Project not found or access denied.");

            var session = await _db.ChatSessions
                .FirstOrDefaultAsync(
                    s => s.Id == sessionId &&
                         s.OrganizationId == organizationId &&
                         s.UserId == userId,
                    cancellationToken);

            if (session is null)
                throw new InvalidOperationException("Chat session not found or access denied.");

            session.ProjectId = projectId;
            await _db.SaveChangesAsync(cancellationToken);
        }

        public async Task RemoveChatFromProjectAsync(
            Guid projectId,
            Guid sessionId,
            int organizationId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var project = await _db.Projects
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    p => p.Id == projectId &&
                         p.OrganizationId == organizationId &&
                         p.UserId == userId &&
                         !p.IsDeleted,
                    cancellationToken);

            if (project is null)
                throw new InvalidOperationException("Project not found or access denied.");

            var session = await _db.ChatSessions
                .FirstOrDefaultAsync(
                    s => s.Id == sessionId &&
                         s.OrganizationId == organizationId &&
                         s.UserId == userId,
                    cancellationToken);

            if (session is null)
                throw new InvalidOperationException("Chat session not found or access denied.");

            if (session.ProjectId != projectId)
                throw new InvalidOperationException("Chat session is not assigned to this project.");

            session.ProjectId = null;
            await _db.SaveChangesAsync(cancellationToken);
        }

        private static ProjectDto ToDto(Project p)
            => new()
            {
                Id = p.Id,
                OrganizationId = p.OrganizationId,
                UserId = p.UserId,
                Name = p.Name,
                Description = p.Description,
                CreatedAt = p.CreatedAt,
                Icon = p.Icon,
                Color = p.Color
            };
    }
}