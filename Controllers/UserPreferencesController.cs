using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Cbrain.Application.Helpers;
using Cbrain.Application.Interfaces;
using Cbrain.DTOs.Common;
using Cbrain.DTOs.Frontend.Requests;

namespace Cbrain.Controllers
{
    [ApiController]
    [Route("api/preferences")]
    [Authorize]
    public sealed class UserPreferencesController : ControllerBase
    {
        private readonly IUserPreferencesService _service;
        private readonly ILogger<UserPreferencesController> _logger;

        public UserPreferencesController(
            IUserPreferencesService service,
            ILogger<UserPreferencesController> logger)
        {
            _service = service;
            _logger = logger;
        }

        /// <summary>
        /// Get the current user's preferences (returns defaults if none saved).
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<ApiResponse<UserPreferencesDto>>> Get(CancellationToken ct)
        {
            try
            {
                var orgIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.GroupSid)?.Value ?? 
                                 User.FindFirst("groupid")?.Value;

                if (string.IsNullOrEmpty(orgIdClaim))
                {
                    return Unauthorized(ApiResponse<UserPreferencesDto>.Fail(
                        "Unauthorized.",
                        new List<ApiError>
                        {
                            new ApiError
                            {
                                Code = "UNAUTHORIZED",
                                Description = "Missing organization claim."
                            }
                        }));
                }

                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var prefs = await _service.GetAsync(orgId, userId, ct);
                return Ok(ApiResponse<UserPreferencesDto>.Ok(prefs));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Missing or invalid userId claim");
                return Unauthorized(ApiResponse<UserPreferencesDto>.Fail(
                    "Unauthorized.",
                    new List<ApiError>
                    {
                        new ApiError
                        {
                            Code = "UNAUTHORIZED",
                            Description = "Missing or invalid userId claim."
                        }
                    }));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while retrieving user preferences");

                var error = new ApiError
                {
                    Code = "UNEXPECTED_ERROR",
                    Description = "An unexpected error occurred while retrieving preferences."
                };

                return StatusCode(500, ApiResponse<UserPreferencesDto>.Fail(
                    "Unexpected error.",
                    new List<ApiError> { error }));
            }
        }

        /// <summary>
        /// Create or update the current user's preferences.
        /// </summary>
        [HttpPut]
        public async Task<ActionResult<ApiResponse<UserPreferencesDto>>> Update(
            [FromBody] UpdateUserPreferencesRequest request,
            CancellationToken ct)
        {
            try
            {
                var orgIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.GroupSid)?.Value ?? 
                                 User.FindFirst("groupid")?.Value;

                if (string.IsNullOrEmpty(orgIdClaim))
                {
                    return Unauthorized(ApiResponse<UserPreferencesDto>.Fail(
                        "Unauthorized.",
                        new List<ApiError>
                        {
                            new ApiError
                            {
                                Code = "UNAUTHORIZED",
                                Description = "Missing organization claim."
                            }
                        }));
                }

                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var updated = await _service.UpdateAsync(orgId, userId, request, ct);
                return Ok(ApiResponse<UserPreferencesDto>.Ok(updated, "Preferences updated."));
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is UnauthorizedAccessException)
            {
                _logger.LogWarning(ex, "Missing or invalid userId claim");
                return Unauthorized(ApiResponse<UserPreferencesDto>.Fail(
                    "Unauthorized.",
                    new List<ApiError>
                    {
                        new ApiError
                        {
                            Code = "UNAUTHORIZED",
                            Description = "Missing or invalid userId claim."
                        }
                    }));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while updating user preferences");

                var error = new ApiError
                {
                    Code = "UNEXPECTED_ERROR",
                    Description = "An unexpected error occurred while updating preferences."
                };

                return StatusCode(500, ApiResponse<UserPreferencesDto>.Fail(
                    "Unexpected error.",
                    new List<ApiError> { error }));
            }
        }
    }
}
