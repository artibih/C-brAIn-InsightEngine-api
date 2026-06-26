using Cbrain.Application.Interfaces;
using Cbrain.Domain.Entities;
using Cbrain.DTOs.Common;
using Cbrain.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Cbrain.Application.Services
{
    public sealed class PreBuiltWorkflowService : IPreBuiltWorkflowService
    {
        private const int MaxPageSize = 100;

        private readonly ApplicationDbContext _db;
        private readonly ILogger<PreBuiltWorkflowService> _logger;

        public PreBuiltWorkflowService(
            ApplicationDbContext db,
            ILogger<PreBuiltWorkflowService> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task<PreBuiltWorkflowDto> CreateAsync(
            int organizationId,
            CreatePreBuiltWorkflowRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (string.IsNullOrWhiteSpace(request.Question))
                throw new ArgumentException("Question is required.", nameof(request));

            var now = DateTime.UtcNow;
            var fileMetadata = await GetValidatedFileAsync(
                request.FileId,
                organizationId,
                cancellationToken);

            var workflow = new PreBuiltWorkflow
            {
                Id = Guid.NewGuid(),
                OrganizationId = organizationId,
                Question = request.Question.Trim(),
                FileId = fileMetadata?.Id,
                FilePath = fileMetadata?.BlobUrl ?? NormalizeOptionalText(request.FilePath),
                Note = NormalizeOptionalText(request.Note),
                CreatedAt = now,
                UpdatedAt = now,
                IsDeleted = false
            };

            _db.PreBuiltWorkflows.Add(workflow);
            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Created pre-built workflow {WorkflowId} for org {OrgId}",
                workflow.Id,
                organizationId);

            return ToDto(workflow);
        }

        public async Task<PreBuiltWorkflowDto> GetAsync(
            Guid id,
            int organizationId,
            CancellationToken cancellationToken = default)
        {
            var workflow = await _db.PreBuiltWorkflows
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == id && x.OrganizationId == organizationId,
                    cancellationToken);

            if (workflow is null)
                throw new InvalidOperationException("Pre-built workflow not found.");

            return ToDto(workflow);
        }

        public async Task<PagedResult<PreBuiltWorkflowDto>> ListAsync(
            int organizationId,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            if (pageNumber <= 0)
                throw new ArgumentOutOfRangeException(nameof(pageNumber), "PageNumber must be greater than zero.");

            if (pageSize <= 0 || pageSize > MaxPageSize)
                throw new ArgumentOutOfRangeException(
                    nameof(pageSize),
                    $"PageSize must be between 1 and {MaxPageSize}.");

            int skip;
            try
            {
                skip = checked((pageNumber - 1) * pageSize);
            }
            catch (OverflowException ex)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pageNumber),
                    ex,
                    "PageNumber is too large for the requested page size.");
            }

            var query = _db.PreBuiltWorkflows
                .AsNoTracking()
                .Where(x => x.OrganizationId == organizationId)
                .OrderByDescending(x => x.CreatedAt);

            var totalCount = await query.CountAsync(cancellationToken);

            var items = await query
                .Skip(skip)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<PreBuiltWorkflowDto>
            {
                Items = items.Select(ToDto).ToList(),
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalCount = totalCount
            };
        }

        public async Task<PreBuiltWorkflowDto> UpdateAsync(
            Guid id,
            int organizationId,
            UpdatePreBuiltWorkflowRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var workflow = await _db.PreBuiltWorkflows
                .FirstOrDefaultAsync(
                    x => x.Id == id && x.OrganizationId == organizationId,
                    cancellationToken);

            if (workflow is null)
                throw new InvalidOperationException("Pre-built workflow not found.");

            if (request.Question is not null)
            {
                if (string.IsNullOrWhiteSpace(request.Question))
                    throw new ArgumentException("Question cannot be empty.", nameof(request));

                workflow.Question = request.Question.Trim();
            }

            if (request.Note is not null)
                workflow.Note = NormalizeOptionalText(request.Note);

            if (request.FileId is not null)
            {
                var fileMetadata = await GetValidatedFileAsync(
                    request.FileId,
                    organizationId,
                    cancellationToken);

                workflow.FileId = fileMetadata?.Id;
                workflow.FilePath = fileMetadata?.BlobUrl ?? NormalizeOptionalText(request.FilePath);
            }
            else if (request.FilePath is not null)
            {
                if (workflow.FileId is not null)
                {
                    throw new ArgumentException(
                        "FilePath cannot be set explicitly while the workflow is linked to a file. Update FileId instead.",
                        nameof(request));
                }

                workflow.FilePath = NormalizeOptionalText(request.FilePath);
            }

            workflow.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Updated pre-built workflow {WorkflowId} for org {OrgId}",
                id,
                organizationId);

            return ToDto(workflow);
        }

        public async Task<bool> DeleteAsync(
            Guid id,
            int organizationId,
            CancellationToken cancellationToken = default)
        {
            var workflow = await _db.PreBuiltWorkflows
                .FirstOrDefaultAsync(
                    x => x.Id == id && x.OrganizationId == organizationId,
                    cancellationToken);

            if (workflow is null)
            {
                _logger.LogWarning(
                    "Pre-built workflow {WorkflowId} not found for org {OrgId}",
                    id,
                    organizationId);

                return false;
            }

            workflow.IsDeleted = true;
            workflow.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Soft deleted pre-built workflow {WorkflowId} for org {OrgId}",
                id,
                organizationId);

            return true;
        }

        private async Task<FileMetadata?> GetValidatedFileAsync(
            Guid? fileId,
            int organizationId,
            CancellationToken cancellationToken)
        {
            if (fileId is null)
                return null;

            var fileMetadata = await _db.FileMetadata
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    x => x.Id == fileId.Value && x.OrganizationId == organizationId,
                    cancellationToken);

            if (fileMetadata is null)
                throw new ArgumentException("Referenced file was not found for this organization.", nameof(fileId));

            if (string.IsNullOrWhiteSpace(fileMetadata.BlobUrl))
                throw new ArgumentException("Referenced file does not have a valid BlobUrl.", nameof(fileId));

            return fileMetadata;
        }

        private static string? NormalizeOptionalText(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static PreBuiltWorkflowDto ToDto(PreBuiltWorkflow workflow) => new()
        {
            Id = workflow.Id,
            OrganizationId = workflow.OrganizationId,
            Question = workflow.Question,
            FileId = workflow.FileId,
            FilePath = workflow.FilePath,
            Note = workflow.Note,
            CreatedAt = workflow.CreatedAt,
            UpdatedAt = workflow.UpdatedAt
        };
    }
}
