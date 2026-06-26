using Azure.Storage.Blobs;
using Cbrain.Application.Config;
using Cbrain.Application.Helpers;
using Cbrain.Application.Interfaces;
using Cbrain.Config;
using Cbrain.Domain.Entities;
using Cbrain.DTOs.Common;
using Cbrain.DTOs.Python.Requests;
using Cbrain.Infrastructure.External.Python;
using Cbrain.Infrastructure.Persistence;
using Cbrain.Infrastructure.Storage;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
namespace Cbrain.Application.Services
{
    public sealed class FileStorageService : IFileStorageService
    {
        private readonly ApplicationDbContext _db;
        private readonly IConfiguration _configuration;
        private readonly ILogger<FileStorageService> _logger;
        private readonly FileStorageOptions _options;
        private readonly PythonAiClient _python;
        private readonly AzureBlobStorageService _blobStorage;
        private readonly BlobServiceClient _blobServiceClient;
        private readonly AzureStorageOptions _azureOptions;


        public FileStorageService(
            ApplicationDbContext db,
            IConfiguration configuration,
            ILogger<FileStorageService> logger,
            IOptions<FileStorageOptions> options,
            IOptions<AzureStorageOptions> azureOptions,
            PythonAiClient python,
            AzureBlobStorageService blobStorage,
            BlobServiceClient blobServiceClient)
        {
            _db = db;
            _configuration = configuration;
            _logger = logger;
            _options = options.Value;
            _azureOptions = azureOptions.Value;
            _blobStorage = blobStorage;
            _python = python;
            _blobServiceClient = blobServiceClient;
        }

        public async Task<IReadOnlyList<UploadedFileDto>> UploadFilesAsync(
         int organizationId,
         string userId,
         IEnumerable<IFormFile> files,
         CancellationToken cancellationToken = default)
        {
            var fileList = files?.ToList() ?? new List<IFormFile>();
            if (fileList.Count == 0)
            {
                _logger.LogWarning(
                    "File upload failed: No files provided. OrganizationId {OrganizationId}, UserId {UserId}",
                    organizationId,userId);

                throw new InvalidOperationException("No files provided for upload.");
            }

            if (fileList.Count > _options.MaxFilesPerUpload)
            {
                _logger.LogWarning(
                    "File upload failed: Too many files ({Count}). Max allowed {Max}. OrganizationId {OrganizationId}, UserId {UserId}",
                    fileList.Count,_options.MaxFilesPerUpload,organizationId,userId);

                throw new InvalidOperationException(
                    $"Too many files. Max allowed is {_options.MaxFilesPerUpload}.");
            }
            _logger.LogInformation(
                "Starting file upload. OrganizationId {OrganizationId}, UserId {UserId}, FileCount {FileCount}",
                organizationId,userId,fileList.Count);

            var result = new List<UploadedFileDto>();

            try
            {
                foreach (var file in fileList)
                {
                    if (file.Length > _options.MaxFileSizeBytes)
                    {
                        _logger.LogWarning(
                            "File too large. FileName {FileName}, SizeBytes {SizeBytes}, MaxAllowed {MaxAllowed}",
                            file.FileName,file.Length,_options.MaxFileSizeBytes);
                        throw new InvalidOperationException(
                            $"File '{file.FileName}' is too large.");
                    }

                    if (!SupportedFileTypes.IsSupported(file, out var reason))
                    {
                        _logger.LogWarning("Unsupported file type. FileName {FileName}, Reason {Reason}",file.FileName,reason);
                        throw new InvalidOperationException(
                            $"File '{file.FileName}' is not supported: {reason}");
                    }

                    var storedFileName = SlugifyFileName.SlugifyStoredFileName(file.FileName);
                    var metadata = new FileMetadata
                    {
                        Id = Guid.NewGuid(),
                        KnowledgeBaseId = null,
                        OrganizationId = organizationId,
                        FileName = file.FileName,
                        StoredFileName = storedFileName,
                        FileSizeBytes = file.Length,
                        ContentType = file.ContentType,
                        UploadedAt = DateTime.UtcNow,
                        UploadedByUserId = userId,
                        IsDeleted = false
                    };

                    var blobPath =
                        $"{organizationId}/{metadata.Id}/{storedFileName}";

                    _logger.LogDebug(
                            "Uploading file to blob storage. FileName {FileName}, BlobPath {BlobPath}",
                            file.FileName,blobPath);

                    var blobUrl = await _blobStorage.UploadAsync(
                        file,
                        blobPath,
                        cancellationToken);

                    metadata.BlobPath = blobPath;
                    metadata.BlobUrl = blobUrl;

                    _db.FileMetadata.Add(metadata);

                    result.Add(new UploadedFileDto
                    {
                        FileId = metadata.Id,
                        FileName = metadata.FileName,
                        ContentType = metadata.ContentType,
                        SizeBytes = metadata.FileSizeBytes,
                        BlobUrl = metadata.BlobUrl
                    });
                }

                await _db.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "File upload completed successfully. OrganizationId {OrganizationId}, UploadedCount {Count}",
                    organizationId,result.Count);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "File upload failed. OrganizationId {OrganizationId}, UserId {UserId}",
                    organizationId,
                    userId);

                throw;
            }
        }

        public async Task<IReadOnlyList<UploadedFileDto>> GetFilesAsync(
        int organizationId,
        CancellationToken cancellationToken = default)
        {
            var files = await _db.FileMetadata
                .AsNoTracking()
                .Where(f =>
                    f.OrganizationId == organizationId &&
                    !f.IsDeleted)
                .OrderByDescending(f => f.UploadedAt)
                .Select(f => new UploadedFileDto
                {
                    FileId = f.Id,
                    FileName = f.FileName,
                    ContentType = f.ContentType,
                    SizeBytes = f.FileSizeBytes,
                    BlobUrl = f.BlobUrl
                })
                .ToListAsync(cancellationToken);

            _logger.LogDebug(
                "Returning {FileCount} files for org {OrgId}",
                files.Count, organizationId);

            return files;
        }
        public async Task<string> ExtractStandardsAsync(
            int organizationId,
            string userId,
            Guid fileId,
            CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Starting standards extraction. OrganizationId {OrganizationId}, FileId {FileId}",
                organizationId, fileId);

            var meta = await _db.FileMetadata
                .AsNoTracking()
                .FirstOrDefaultAsync(f =>
                    f.Id == fileId &&
                    f.OrganizationId == organizationId &&
                    !f.IsDeleted,
                    cancellationToken);

            if (meta is null)
            {
                _logger.LogWarning(
                    "Standards extraction failed: File not found. OrganizationId {OrganizationId}, FileId {FileId}",
                    organizationId, fileId);

                throw new InvalidOperationException("File not found or not accessible.");
            }

            var req = new PythonExtractStandardsRequest
            {
                BlobUrl = meta.BlobUrl,
                OrgID = organizationId.ToString(),
                UserID = userId
            };

            var result = await _python.ExtractStandardsFromUploadAsync(req, cancellationToken);

            _logger.LogInformation(
                "Standards extraction completed for file {FileId} in org {OrgId}",
                fileId, organizationId);

            return result;
        }

        private static string GuessContentType(string fileName, string fallback = "application/octet-stream")
        {
            var provider = new FileExtensionContentTypeProvider();
            return provider.TryGetContentType(fileName, out var ct) ? ct : fallback;
        }
        public async Task<Guid> SaveImportedFileAsync(
            int organizationId,
            string userId,
            string fileName,
            string contentType,
            byte[] bytes,
            CancellationToken cancellationToken = default)
        {
            if (bytes is null || bytes.Length == 0)
            {
                _logger.LogWarning(
                    "Imported file is empty. OrganizationId {OrganizationId}, FileName {FileName}",
                    organizationId,fileName);

                throw new InvalidOperationException("Imported file is empty.");
            }

            if (bytes.Length > _options.MaxFileSizeBytes)
            {
                _logger.LogWarning(
                    "Imported file too large. FileName {FileName}, SizeBytes {SizeBytes}",
                    fileName, bytes.Length);

                throw new InvalidOperationException($"File '{fileName}' is too large.");
            }

            _logger.LogInformation(
                "Saving imported file. OrganizationId {OrganizationId}, FileName {FileName}, SizeBytes {SizeBytes}",
                organizationId,fileName,bytes.Length);

            var storedFileName = SlugifyFileName.SlugifyStoredFileName(fileName);
            var guessed = GuessContentType(fileName);
            var finalContentType =
                string.IsNullOrWhiteSpace(contentType) || contentType == "application/octet-stream"
                    ? guessed
                    : contentType;


            var metadata = new FileMetadata
            {
                Id = Guid.NewGuid(),
                KnowledgeBaseId = null,
                OrganizationId = organizationId,
                FileName = fileName,
                StoredFileName = storedFileName,
                FileSizeBytes = bytes.Length,
                ContentType = finalContentType,
                UploadedAt = DateTime.UtcNow,
                UploadedByUserId = userId,
                IsDeleted = false
            };

            var blobPath = $"{organizationId}/{metadata.Id}/{storedFileName}";

            var blobUrl = await _blobStorage.UploadBytesAsync(
                bytes,
                contentType: finalContentType,
                blobPath: blobPath,
                ct: cancellationToken);

            metadata.BlobPath = blobPath;
            metadata.BlobUrl = blobUrl;

            _db.FileMetadata.Add(metadata);
            await _db.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Imported file {FileId} saved and uploaded to storage. Size: {SizeBytes} bytes",
                metadata.Id, metadata.FileSizeBytes);

            return metadata.Id;
        }
        public async Task<UploadedFileDto?> GetFileMetaAsync(int organizationId, Guid fileId, CancellationToken ct = default)
        {
            return await _db.FileMetadata
                .AsNoTracking()
                .Where(f => f.OrganizationId == organizationId && f.Id == fileId && !f.IsDeleted)
                .Select(f => new UploadedFileDto
                {
                    FileId = f.Id,
                    FileName = f.FileName,
                    ContentType = f.ContentType,
                    SizeBytes = f.FileSizeBytes,
                    BlobUrl = f.BlobUrl,
                })
                .FirstOrDefaultAsync(ct);
        }
        public async Task<string> GetDownloadUrlAsync(
         string blobUrl,
         CancellationToken cancellationToken = default)
        {
            _logger.LogInformation(
                "Generating download url | BlobUrl={BlobUrl}",
                blobUrl);

            var uri = new Uri(blobUrl);

            var segments =
                uri.AbsolutePath
                    .TrimStart('/')
                    .Split('/');

            if (segments.Length < 2)
            {
                _logger.LogError(
                    "Invalid blob url: {BlobUrl}",
                    blobUrl);

                throw new InvalidOperationException(
                    $"Invalid blob url: {blobUrl}");
            }

            var containerName = segments[0];

            var blobName =
                Uri.UnescapeDataString(
                    string.Join("/", segments.Skip(1)));

            _logger.LogInformation(
                "Parsed blob url | Host={Host} Container={Container} Blob={Blob}",
                uri.Host,
                containerName,
                blobName);

            BlobServiceClient blobServiceClient =
                _blobServiceClient;

            bool isArtifactStorage = false;

            var defaultHost = _blobServiceClient.Uri.Host;
            string ? artifactHost = null;
            
            if (!string.IsNullOrWhiteSpace(_azureOptions.ArtifactsUrl) && Uri.TryCreate(_azureOptions.ArtifactsUrl, UriKind.Absolute, out var artifactUri))
            {
                artifactHost = artifactUri.Host;
            }
            
            if (!uri.Host.Equals(defaultHost, StringComparison.OrdinalIgnoreCase) && !string.Equals(uri.Host, artifactHost, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Unsupported blob host: {uri.Host}");
            }

            //
            // Artifact storage detection
            //
            if (artifactHost is not null && uri.Host.Equals(artifactHost, StringComparison.OrdinalIgnoreCase))
            {
                isArtifactStorage = true;
                if (string.IsNullOrWhiteSpace(_azureOptions.ArtifactsConnectionString))
                {
                    throw new InvalidOperationException("Artifacts storage is not fully configured.");
                }

                _logger.LogInformation(
                    "Artifact storage detected.");

                blobServiceClient =
                    new BlobServiceClient(
                        _azureOptions.ArtifactsConnectionString);
            }

            var container =
                blobServiceClient
                    .GetBlobContainerClient(
                        containerName);

            var blob =
                container.GetBlobClient(
                    blobName);

            var exists =
                await blob.ExistsAsync(
                    cancellationToken);

            if (!exists)
            {
                _logger.LogWarning(
                    "Blob not found | Container={Container} Blob={Blob}",
                    containerName,
                    blobName);

                throw new InvalidOperationException(
                    $"File not found: {blobName}");
            }

            _logger.LogInformation(
                "Blob exists. Generating SAS token.");

            var sasBuilder =
                new Azure.Storage.Sas.BlobSasBuilder
                {
                    BlobContainerName =
                        containerName,

                    BlobName =
                        blobName,

                    Resource = "b",

                    ExpiresOn =
                        DateTimeOffset.UtcNow
                            .AddMinutes(10)
                };

            sasBuilder.SetPermissions(
                Azure.Storage.Sas.BlobSasPermissions.Read);

            string sas;

            //
            // ARTIFACT STORAGE
            // Use Shared Key SAS
            //
            if (isArtifactStorage)
            {
                _logger.LogInformation(
                    "Generating Shared Key SAS for artifact storage.");

                var values =
                _azureOptions
                    .ArtifactsConnectionString
                    .Split(';')
                    .Select(x => x.Split('=', 2))
                    .ToDictionary(
                        x => x[0],
                        x => x.Length > 1 ? x[1] : "");
                if (!values.TryGetValue("AccountName", out var accountName) || string.IsNullOrWhiteSpace(accountName) ||
                    !values.TryGetValue("AccountKey", out var accountKey) || string.IsNullOrWhiteSpace(accountKey))
                {
                    throw new InvalidOperationException("ArtifactsConnectionString must include AccountName and AccountKey.");
                }

                var credential = new Azure.Storage.StorageSharedKeyCredential(accountName, accountKey);

                sas =
                    sasBuilder
                        .ToSasQueryParameters(
                            credential)
                        .ToString();
            }

            //
            // DEFAULT STORAGE
            // Use User Delegation SAS
            //
            else
            {
                _logger.LogInformation(
                    "Generating User Delegation SAS.");

                var delegationKey =
                    await blobServiceClient
                        .GetUserDelegationKeyAsync(
                            DateTimeOffset.UtcNow,
                            DateTimeOffset.UtcNow.AddMinutes(15),
                            cancellationToken);

                sas =
                    sasBuilder
                        .ToSasQueryParameters(
                            delegationKey.Value,
                            blobServiceClient.AccountName)
                        .ToString();
            }

            var downloadBaseUrl = uri.GetLeftPart(UriPartial.Path);
            
            var downloadUrl = $"{downloadBaseUrl}?{sas}";

            _logger.LogInformation("Download url generated successfully.");

            return downloadUrl;
        }
    }
}
