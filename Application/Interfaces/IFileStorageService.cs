using Cbrain.DTOs.Common;

namespace Cbrain.Application.Interfaces
{
    public interface IFileStorageService
    {
        Task<IReadOnlyList<UploadedFileDto>> UploadFilesAsync(
            int organizationId,
            string userId,
            IEnumerable<IFormFile> files,
            CancellationToken cancellationToken = default);
        Task<IReadOnlyList<UploadedFileDto>> GetFilesAsync(
            int organizationId,
            CancellationToken cancellationToken = default);
        Task<string> ExtractStandardsAsync(
            int organizationId,
            string userId,
            Guid fileId,
            CancellationToken cancellationToken = default);
        Task<string> GetDownloadUrlAsync(
            string blobUrl,
            CancellationToken cancellationToken = default);
    }
}
