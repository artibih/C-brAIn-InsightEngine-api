using Cbrain.Application.Interfaces;
using Cbrain.Application.Helpers;
using Cbrain.DTOs.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cbrain.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ProjectsController : ControllerBase
    {
        private readonly IProjectService _projectService;
        private readonly ILogger<ProjectsController> _logger;

        public ProjectsController(IProjectService projectService, ILogger<ProjectsController> logger)
        {
            _projectService = projectService;
            _logger = logger;
        }

        [HttpPost("{projectId:guid}/chats/{sessionId:guid}")]
        public async Task<ActionResult<ApiResponse>> AddChatToProject(Guid projectId, Guid sessionId, CancellationToken cancellationToken)
        {
            try
            {
                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();
                await _projectService.AddChatToProjectAsync(projectId, sessionId, orgId, userId, cancellationToken);
                return Ok(ApiResponse.Ok("Chat added to project."));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Failed to add chat {SessionId} to project {ProjectId}", sessionId, projectId);
                return BadRequest(ApiResponse.Fail("Failed to add chat to project", new List<ApiError> { new ApiError { Code = "VALIDATION_ERROR", Description = ex.Message } }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error adding chat {SessionId} to project {ProjectId}", sessionId, projectId);
                return StatusCode(500, ApiResponse.Fail("Unexpected error", new List<ApiError> { new ApiError { Code = "UNEXPECTED_ERROR", Description = "Failed to add chat to project." } }));
            }
        }

        [HttpDelete("{projectId:guid}/chats/{sessionId:guid}")]
        public async Task<ActionResult<ApiResponse>> RemoveChatFromProject(Guid projectId, Guid sessionId, CancellationToken cancellationToken)
        {
            try
            {
                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();
                await _projectService.RemoveChatFromProjectAsync(projectId, sessionId, orgId, userId, cancellationToken);
                return Ok(ApiResponse.Ok("Chat removed from project."));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Failed to remove chat {SessionId} from project {ProjectId}", sessionId, projectId);
                return BadRequest(ApiResponse.Fail("Failed to remove chat from project", new List<ApiError> { new ApiError { Code = "VALIDATION_ERROR", Description = ex.Message } }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error removing chat {SessionId} from project {ProjectId}", sessionId, projectId);
                return StatusCode(500, ApiResponse.Fail("Unexpected error", new List<ApiError> { new ApiError { Code = "UNEXPECTED_ERROR", Description = "Failed to remove chat from project." } }));
            }
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse<ProjectDto>>> Create([FromBody] CreateProjectRequest req, CancellationToken cancellationToken)
        {
            try
            {
                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();
                var dto = await _projectService.CreateProjectAsync(orgId, userId, req, cancellationToken);
                return CreatedAtAction(nameof(Get), new { id = dto.Id }, ApiResponse<ProjectDto>.Ok(dto));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Validation error creating project");
                return BadRequest(ApiResponse<ProjectDto>.Fail("Validation failed", new List<ApiError> { new ApiError { Code = "VALIDATION_ERROR", Description = ex.Message } }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error creating project");
                return StatusCode(500, ApiResponse<ProjectDto>.Fail("Unexpected error", new List<ApiError> { new ApiError { Code = "UNEXPECTED_ERROR", Description = "Failed to create project." } }));
            }
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<ApiResponse<ProjectDto>>> Get(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();
                var dto = await _projectService.GetProjectAsync(id, orgId, userId, cancellationToken);
                return Ok(ApiResponse<ProjectDto>.Ok(dto));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Project not found {ProjectId}", id);
                return NotFound(ApiResponse<ProjectDto>.Fail("Project not found", new List<ApiError> { new ApiError { Code = "NOT_FOUND", Description = ex.Message } }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error fetching project {ProjectId}", id);
                return StatusCode(500, ApiResponse<ProjectDto>.Fail("Unexpected error", new List<ApiError> { new ApiError { Code = "UNEXPECTED_ERROR", Description = "Failed to fetch project." } }));
            }
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<ProjectDto>>>> List(CancellationToken cancellationToken)
        {
            try
            {
                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();
                var items = await _projectService.ListProjectsAsync(orgId, userId, cancellationToken);
                return Ok(ApiResponse<IReadOnlyList<ProjectDto>>.Ok(items));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error listing projects");
                return StatusCode(500, ApiResponse<IReadOnlyList<ProjectDto>>.Fail("Unexpected error", new List<ApiError> { new ApiError { Code = "UNEXPECTED_ERROR", Description = "Failed to list projects." } }));
            }
        }

        [HttpPut("{id:guid}")]
        public async Task<ActionResult<ApiResponse<ProjectDto>>> Update(Guid id, [FromBody] UpdateProjectRequest req, CancellationToken cancellationToken)
        {
            try
            {
                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();
                var dto = await _projectService.UpdateProjectAsync(id, orgId, userId, req, cancellationToken);
                return Ok(ApiResponse<ProjectDto>.Ok(dto));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Project not found {ProjectId} for update", id);
                return NotFound(ApiResponse<ProjectDto>.Fail("Project not found", new List<ApiError> { new ApiError { Code = "NOT_FOUND", Description = ex.Message } }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error updating project {ProjectId}", id);
                return StatusCode(500, ApiResponse<ProjectDto>.Fail("Unexpected error", new List<ApiError> { new ApiError { Code = "UNEXPECTED_ERROR", Description = "Failed to update project." } }));
            }
        }

        [HttpDelete("{id:guid}")]
        public async Task<ActionResult<ApiResponse>> Delete(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();
                var deleted = await _projectService.DeleteProjectAsync(id, orgId, userId, cancellationToken);
                if (!deleted)
                    return NotFound(ApiResponse.Fail("Project not found.", new List<ApiError> { new ApiError { Code = "NOT_FOUND", Description = "Project not found." } }));

                return Ok(ApiResponse.Ok("Project deleted."));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error deleting project {ProjectId}", id);
                return StatusCode(500, ApiResponse.Fail("Unexpected error", new List<ApiError> { new ApiError { Code = "UNEXPECTED_ERROR", Description = "Failed to delete project." } }));
            }
        }
    }
}
