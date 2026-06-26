using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Cbrain.Application.Config;
using Microsoft.Extensions.Options;

namespace Cbrain.Infrastructure.Storage
{
    public sealed class AzureBlobStorageService
    {
        private readonly BlobContainerClient _container;
        private readonly ILogger<AzureBlobStorageService> _logger;

        public AzureBlobStorageService(
            IOptions<AzureStorageOptions> options,
            ILogger<AzureBlobStorageService> logger)
        {
            var cfg = options.Value;
            _logger = logger;

            _container = new BlobContainerClient(
                cfg.ConnectionString,
                cfg.ContainerName);

            _container.CreateIfNotExists();
        }

        public async Task<string> UploadAsync(
            IFormFile file,
            string blobPath,
            CancellationToken ct)
        {
            _logger.LogDebug("Starting blob upload to {BlobPath}", blobPath);

            var blob = _container.GetBlobClient(blobPath);

            await using var stream = file.OpenReadStream();

            var headers = new BlobHttpHeaders
            {
                ContentType = string.IsNullOrWhiteSpace(file.ContentType)
                    ? "application/octet-stream"
                    : file.ContentType
            };

            await blob.UploadAsync(
                stream,
                new BlobUploadOptions { HttpHeaders = headers },
                ct);

            _logger.LogInformation(
                "Blob uploaded: {BlobPath} ({SizeBytes} bytes)",
                blobPath, file.Length);

            return blob.Uri.ToString();
        }

        public async Task<string> UploadBytesAsync(
            byte[] bytes,
            string contentType,
            string blobPath,
            CancellationToken ct = default)
        {
            if (bytes == null || bytes.Length == 0)
                throw new ArgumentException("Bytes cannot be empty.", nameof(bytes));

            _logger.LogDebug("Starting blob byte-upload to {BlobPath} ({SizeBytes} bytes)", blobPath, bytes.Length);

            var blob = _container.GetBlobClient(blobPath);

            await using var stream = new MemoryStream(bytes);

            var headers = new BlobHttpHeaders
            {
                ContentType = string.IsNullOrWhiteSpace(contentType)
                    ? "application/octet-stream"
                    : contentType
            };

            await blob.UploadAsync(
                stream,
                new BlobUploadOptions { HttpHeaders = headers },
                ct);

            _logger.LogInformation(
                "Blob uploaded (bytes): {BlobPath} ({SizeBytes} bytes)",
                blobPath, bytes.Length);

            return blob.Uri.ToString();
        }
    }
}
