using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Cbrain.Application.Interfaces;
using Cbrain.DTOs.Common;
using Cbrain.Application.Helpers;

namespace Cbrain.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class FilesController : ControllerBase
    {
        private readonly IFileStorageService _fileStorageService;
        private readonly ILogger<FilesController> _logger;

        public FilesController(
            IFileStorageService fileStorageService,
            ILogger<FilesController> logger)
        {
            _fileStorageService = fileStorageService;
            _logger = logger;
        }

        /// <summary>
        /// Upload one or more files and get back their IDs.
        /// </summary>
        [HttpPost]
        [RequestSizeLimit(50_000_000)] // 50 MB total, example
        public async Task<ActionResult<ApiResponse<IReadOnlyList<UploadedFileDto>>>> Upload(
            [FromForm] List<IFormFile> files,
            CancellationToken cancellationToken)
        {
            try
            {
                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var uploaded = await _fileStorageService.UploadFilesAsync(
                    orgId,
                    userId,
                    files,
                    cancellationToken);

                return Ok(ApiResponse<IReadOnlyList<UploadedFileDto>>.Ok(uploaded));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "File upload failed");
                return BadRequest(ApiResponse<IReadOnlyList<UploadedFileDto>>.Fail(
                    ex.Message,
                    null));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error during file upload");
                return StatusCode(500, ApiResponse<IReadOnlyList<UploadedFileDto>>.Fail(
                    "Unexpected error during file upload.",
                    null));
            }
        }
        /// <summary>
        /// List all uploaded files for the current organization.
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<ApiResponse<IReadOnlyList<UploadedFileDto>>>> GetAll(
            CancellationToken cancellationToken)
        {
            try
            {
                var orgId = User.GetOrganizationId();

                var files = await _fileStorageService.GetFilesAsync(
                    orgId,
                    cancellationToken);

                return Ok(ApiResponse<IReadOnlyList<UploadedFileDto>>.Ok(files));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while listing files");

                return StatusCode(500,
                    ApiResponse<IReadOnlyList<UploadedFileDto>>.Fail(
                        "Unexpected error while listing files.",
                        null));
            }
        }
        /// <summary>
        /// Extract compliance standards from an uploaded file.
        /// </summary>
        [HttpGet("{fileId:guid}/standards")]
        public async Task<ActionResult<ApiResponse<string>>> ExtractStandards(
            Guid fileId,
            CancellationToken cancellationToken)
        {
            try
            {
                var orgId = User.GetOrganizationId();
                var userId = User.GetUserId();

                var standards = await _fileStorageService.ExtractStandardsAsync(
                    orgId,
                    userId,
                    fileId,
                    cancellationToken);

                return Ok(ApiResponse<string>.Ok(standards));
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning("Standards extraction failed for file {FileId}: {Reason}", fileId, ex.Message);
                return BadRequest(ApiResponse<string>.Fail(ex.Message, null));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error while extracting standards for file {FileId}", fileId);
                return StatusCode(500, ApiResponse<string>.Fail("Unexpected error.", null));
            }
        }
        [HttpGet("download")]
        public async Task<ActionResult<ApiResponse<string>>> Download(
            [FromQuery] string blobUrl,
            CancellationToken cancellationToken)
        {
            try
            {
                var url =
                    await _fileStorageService
                        .GetDownloadUrlAsync(
                            blobUrl,
                            cancellationToken);

                return Ok(
                    ApiResponse<string>.Ok(url));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed generating download url");

                return BadRequest(
                    ApiResponse<string>.Fail(
                        ex.Message,
                        null));
            }
        }
    }
}
