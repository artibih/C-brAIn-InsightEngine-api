using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Cbrain.Application.Helpers;
using Cbrain.Application.Interfaces;
using Cbrain.DTOs.Common;
using Cbrain.DTOs.Requests;

namespace Cbrain.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public sealed class FeedbackController : ControllerBase
    {
        private readonly IFeedbackService _service;
        private readonly ILogger<FeedbackController> _logger;

        public FeedbackController(IFeedbackService service, ILogger<FeedbackController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>
        /// Submit feedback.
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<ApiResponse<FeedbackDto>>> Submit(
            [FromBody] SubmitFeedbackRequest request,
            CancellationToken ct)
        {
            try
            {
                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var dto = await _service.SubmitFeedbackAsync(orgId, userId, request, ct);
                return CreatedAtAction(nameof(GetById), new { id = dto.Id }, ApiResponse<FeedbackDto>.Ok(dto, "Feedback submitted."));
            }
            catch (Exception ex) when (ex is InvalidOperationException)
            {
                _logger.LogWarning(ex, "Validation error submitting feedback");
                return BadRequest(ApiResponse<FeedbackDto>.Fail(
                    ex.Message,
                    new List<ApiError>
                    {
                        new ApiError { Code = "VALIDATION_ERROR", Description = ex.Message }
                    }));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error submitting feedback");
                return StatusCode(500, ApiResponse<FeedbackDto>.Fail(
                    "Unexpected error.",
                    new List<ApiError>
                    {
                        new ApiError { Code = "UNEXPECTED_ERROR", Description = "An unexpected error occurred while submitting feedback." }
                    }));
            }
        }

        /// <summary>
        /// List all feedback for the organization (paginated).
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<ApiResponse<PagedResult<FeedbackDto>>>> List(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken ct = default)
        {
            try
            {
                var orgId = User.GetOrganizationId();

                var result = await _service.ListFeedbackAsync(orgId, pageNumber, pageSize, ct);
                return Ok(ApiResponse<PagedResult<FeedbackDto>>.Ok(result));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Auth error listing feedback");
                return Unauthorized(ApiResponse<PagedResult<FeedbackDto>>.Fail(
                    "Unauthorized.",
                    new List<ApiError>
                    {
                        new ApiError { Code = "UNAUTHORIZED", Description = "Missing or invalid claims." }
                    }));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error listing feedback");
                return StatusCode(500, ApiResponse<PagedResult<FeedbackDto>>.Fail(
                    "Unexpected error.",
                    new List<ApiError>
                    {
                        new ApiError { Code = "UNEXPECTED_ERROR", Description = "An unexpected error occurred while listing feedback." }
                    }));
            }
        }

        /// <summary>
        /// List feedback submitted by the current user (paginated).
        /// </summary>
        [HttpGet("my")]
        public async Task<ActionResult<ApiResponse<PagedResult<FeedbackDto>>>> ListMy(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken ct = default)
        {
            try
            {
                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var result = await _service.ListUserFeedbackAsync(orgId, userId, pageNumber, pageSize, ct);
                return Ok(ApiResponse<PagedResult<FeedbackDto>>.Ok(result));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Auth error listing user feedback");
                return Unauthorized(ApiResponse<PagedResult<FeedbackDto>>.Fail(
                    "Unauthorized.",
                    new List<ApiError>
                    {
                        new ApiError { Code = "UNAUTHORIZED", Description = "Missing or invalid claims." }
                    }));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error listing user feedback");
                return StatusCode(500, ApiResponse<PagedResult<FeedbackDto>>.Fail(
                    "Unexpected error.",
                    new List<ApiError>
                    {
                        new ApiError { Code = "UNEXPECTED_ERROR", Description = "An unexpected error occurred while listing feedback." }
                    }));
            }
        }

        /// <summary>
        /// List all feedback across all organizations (admin only).
        /// </summary>
        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<ApiResponse<PagedResult<FeedbackDto>>>> ListAll(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken ct = default)
        {
            try
            {
                var result = await _service.ListAllFeedbackAsync(pageNumber, pageSize, ct);
                return Ok(ApiResponse<PagedResult<FeedbackDto>>.Ok(result));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error listing all feedback (admin)");
                return StatusCode(500, ApiResponse<PagedResult<FeedbackDto>>.Fail(
                    "Unexpected error.",
                    new List<ApiError>
                    {
                        new ApiError { Code = "UNEXPECTED_ERROR", Description = "An unexpected error occurred while listing feedback." }
                    }));
            }
        }

        /// <summary>
        /// Get a single feedback by ID.
        /// </summary>
        [HttpGet("{id:guid}")]
        public async Task<ActionResult<ApiResponse<FeedbackDto>>> GetById(Guid id, CancellationToken ct)
        {
            try
            {
                var orgId = User.GetOrganizationId();

                var dto = await _service.GetFeedbackAsync(id, orgId, ct);
                return Ok(ApiResponse<FeedbackDto>.Ok(dto));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Feedback {FeedbackId} not found", id);
                return NotFound(ApiResponse<FeedbackDto>.Fail(
                    ex.Message,
                    new List<ApiError>
                    {
                        new ApiError { Code = "NOT_FOUND", Description = ex.Message }
                    }));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error getting feedback {FeedbackId}", id);
                return StatusCode(500, ApiResponse<FeedbackDto>.Fail(
                    "Unexpected error.",
                    new List<ApiError>
                    {
                        new ApiError { Code = "UNEXPECTED_ERROR", Description = "An unexpected error occurred while retrieving feedback." }
                    }));
            }
        }
    }
}
