using Cbrain.Config;
using Cbrain.Domain.Entities;

namespace Cbrain.Helpers;

public static class FileMetadataThumbnailExtensions
{
    public static async Task<string?> TryGetThumbDataUrlAsync(
        this FileMetadata meta,
        FileStorageOptions options,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(meta.ThumbnailStoredFileName))
            return null;

        if (string.IsNullOrWhiteSpace(options.RootPath))
            return null;

        var thumbPath = Path.Combine(
            options.RootPath,
            meta.OrganizationId.ToString(),
            "thumbs",
            meta.ThumbnailStoredFileName);

        if (!File.Exists(thumbPath))
            return null;

        var bytes = await File.ReadAllBytesAsync(thumbPath, ct);

        return ThumbnailHelper.ToDataUrl(
            bytes,
            meta.ThumbnailContentType ?? "image/jpeg");
    }
}
