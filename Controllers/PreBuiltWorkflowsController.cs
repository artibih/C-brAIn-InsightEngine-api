using Cbrain.Application.Helpers;
using Cbrain.Application.Interfaces;
using Cbrain.DTOs.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Cbrain.Controllers
{
    [ApiController]
    [Route("api/pre-built-workflows")]
    [Authorize]
    public sealed class PreBuiltWorkflowsController : ControllerBase
    {
        private readonly IPreBuiltWorkflowService _service;
        private readonly ILogger<PreBuiltWorkflowsController> _logger;

        public PreBuiltWorkflowsController(
            IPreBuiltWorkflowService service,
            ILogger<PreBuiltWorkflowsController> logger)
        {
            _service = service;
            _logger = logger;
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponse<PreBuiltWorkflowDto>>> Create(
            [FromBody] CreatePreBuiltWorkflowRequest request,
            CancellationToken cancellationToken)
        {
            if (!TryGetOrganizationId(out var organizationId, out var authError))
            {
                return Unauthorized(ApiResponse<PreBuiltWorkflowDto>.Fail(
                    "Unauthorized.",
                    new List<ApiError> { authError }));
            }

            try
            {
                var result = await _service.CreateAsync(organizationId, request, cancellationToken);

                return CreatedAtAction(
                    nameof(GetById),
                    new { id = result.Id },
                    ApiResponse<PreBuiltWorkflowDto>.Ok(result));
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Validation error creating pre-built workflow");

                return BadRequest(ApiResponse<PreBuiltWorkflowDto>.Fail(
                    "Validation failed.",
                    new List<ApiError>
                    {
                        new ApiError { Code = "VALIDATION_ERROR", Description = ex.Message }
                    }));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error creating pre-built workflow");

                return StatusCode(500, ApiResponse<PreBuiltWorkflowDto>.Fail(
                    "Unexpected error.",
                    new List<ApiError>
                    {
                        new ApiError
                        {
                            Code = "UNEXPECTED_ERROR",
                            Description = "An unexpected error occurred while creating the pre-built workflow."
                        }
                    }));
            }
        }

        [HttpGet("{id:guid}")]
        public async Task<ActionResult<ApiResponse<PreBuiltWorkflowDto>>> GetById(
            Guid id,
            CancellationToken cancellationToken)
        {
            if (!TryGetOrganizationId(out var organizationId, out var authError))
            {
                return Unauthorized(ApiResponse<PreBuiltWorkflowDto>.Fail(
                    "Unauthorized.",
                    new List<ApiError> { authError }));
            }

            try
            {
                var result = await _service.GetAsync(id, organizationId, cancellationToken);

                return Ok(ApiResponse<PreBuiltWorkflowDto>.Ok(result));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Pre-built workflow {WorkflowId} not found", id);

                return NotFound(ApiResponse<PreBuiltWorkflowDto>.Fail(
                    "Pre-built workflow not found.",
                    new List<ApiError>
                    {
                        new ApiError { Code = "NOT_FOUND", Description = ex.Message }
                    }));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error getting pre-built workflow {WorkflowId}", id);

                return StatusCode(500, ApiResponse<PreBuiltWorkflowDto>.Fail(
                    "Unexpected error.",
                    new List<ApiError>
                    {
                        new ApiError
                        {
                            Code = "UNEXPECTED_ERROR",
                            Description = "An unexpected error occurred while retrieving the pre-built workflow."
                        }
                    }));
            }
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponse<PagedResult<PreBuiltWorkflowDto>>>> List(
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            if (!TryGetOrganizationId(out var organizationId, out var authError))
            {
                return Unauthorized(ApiResponse<PagedResult<PreBuiltWorkflowDto>>.Fail(
                    "Unauthorized.",
                    new List<ApiError> { authError }));
            }

            try
            {
                var result = await _service.ListAsync(organizationId, pageNumber, pageSize, cancellationToken);

                return Ok(ApiResponse<PagedResult<PreBuiltWorkflowDto>>.Ok(result));
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(
                    ex,
                    "Validation error listing pre-built workflows (page {PageNumber}, size {PageSize})",
                    pageNumber,
                    pageSize);

                return BadRequest(ApiResponse<PagedResult<PreBuiltWorkflowDto>>.Fail(
                    "Validation failed.",
                    new List<ApiError>
                    {
                        new ApiError { Code = "VALIDATION_ERROR", Description = ex.Message }
                    }));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error listing pre-built workflows (page {PageNumber}, size {PageSize})",
                    pageNumber,
                    pageSize);

                return StatusCode(500, ApiResponse<PagedResult<PreBuiltWorkflowDto>>.Fail(
                    "Unexpected error.",
                    new List<ApiError>
                    {
                        new ApiError
                        {
                            Code = "UNEXPECTED_ERROR",
                            Description = "An unexpected error occurred while listing pre-built workflows."
                        }
                    }));
            }
        }

        [HttpPut("{id:guid}")]
        public async Task<ActionResult<ApiResponse<PreBuiltWorkflowDto>>> Update(
            Guid id,
            [FromBody] UpdatePreBuiltWorkflowRequest request,
            CancellationToken cancellationToken)
        {
            if (!TryGetOrganizationId(out var organizationId, out var authError))
            {
                return Unauthorized(ApiResponse<PreBuiltWorkflowDto>.Fail(
                    "Unauthorized.",
                    new List<ApiError> { authError }));
            }

            try
            {
                var result = await _service.UpdateAsync(id, organizationId, request, cancellationToken);

                return Ok(ApiResponse<PreBuiltWorkflowDto>.Ok(result));
            }
            catch (ArgumentException ex)
            {
                _logger.LogWarning(ex, "Validation error updating pre-built workflow {WorkflowId}", id);

                return BadRequest(ApiResponse<PreBuiltWorkflowDto>.Fail(
                    "Validation failed.",
                    new List<ApiError>
                    {
                        new ApiError { Code = "VALIDATION_ERROR", Description = ex.Message }
                    }));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Pre-built workflow {WorkflowId} not found for update", id);

                return NotFound(ApiResponse<PreBuiltWorkflowDto>.Fail(
                    "Pre-built workflow not found.",
                    new List<ApiError>
                    {
                        new ApiError { Code = "NOT_FOUND", Description = ex.Message }
                    }));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error updating pre-built workflow {WorkflowId}", id);

                return StatusCode(500, ApiResponse<PreBuiltWorkflowDto>.Fail(
                    "Unexpected error.",
                    new List<ApiError>
                    {
                        new ApiError
                        {
                            Code = "UNEXPECTED_ERROR",
                            Description = "An unexpected error occurred while updating the pre-built workflow."
                        }
                    }));
            }
        }

        [HttpDelete("{id:guid}")]
        public async Task<ActionResult<ApiResponse>> Delete(
            Guid id,
            CancellationToken cancellationToken)
        {
            if (!TryGetOrganizationId(out var organizationId, out var authError))
            {
                return Unauthorized(ApiResponse.Fail(
                    "Unauthorized.",
                    new List<ApiError> { authError }));
            }

            try
            {
                var deleted = await _service.DeleteAsync(id, organizationId, cancellationToken);

                if (!deleted)
                {
                    return NotFound(ApiResponse.Fail(
                        "Pre-built workflow not found.",
                        new List<ApiError>
                        {
                            new ApiError { Code = "NOT_FOUND", Description = "Pre-built workflow not found." }
                        }));
                }

                return Ok(ApiResponse.Ok("Pre-built workflow deleted."));
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error deleting pre-built workflow {WorkflowId}", id);

                return StatusCode(500, ApiResponse.Fail(
                    "Unexpected error.",
                    new List<ApiError>
                    {
                        new ApiError
                        {
                            Code = "UNEXPECTED_ERROR",
                            Description = "An unexpected error occurred while deleting the pre-built workflow."
                        }
                    }));
            }
        }

        private bool TryGetOrganizationId(out int organizationId, out ApiError error)
        {
            try
            {
                organizationId = User.GetOrganizationId();
                error = null!;
                return true;
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Missing or invalid organization claim");
                organizationId = default;
                error = new ApiError
                {
                    Code = "UNAUTHORIZED",
                    Description = "Missing or invalid organization claim."
                };
                return false;
            }
        }
    }
}
