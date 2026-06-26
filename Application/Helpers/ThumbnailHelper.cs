using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Processing;

public static class ThumbnailHelper
{
    public static async Task<(string thumbFileName, string contentType)?> TryCreateImageThumbAsync(
        Stream originalFileStream,
        string thumbsDir,
        string baseName,
        CancellationToken ct)
    {
        if (originalFileStream.CanSeek)
            originalFileStream.Position = 0;

        try
        {
            using var image = await Image.LoadAsync(originalFileStream, ct);

            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Mode = ResizeMode.Max,
                Size = new Size(320, 320)
            }));

            Directory.CreateDirectory(thumbsDir);

            var thumbFileName = $"thumb_{baseName}.jpg";
            var thumbPath = Path.Combine(thumbsDir, thumbFileName);

            await image.SaveAsync(
                thumbPath,
                new JpegEncoder { Quality = 75 },
                ct);

            return (thumbFileName, "image/jpeg");
        }
        catch
        {
            return null;
        }
    }

    public static string ToDataUrl(byte[] bytes, string contentType)
        => $"data:{contentType};base64,{Convert.ToBase64String(bytes)}";
    public static bool SupportsImageThumbnail(IFormFile file)
    {
        if (string.IsNullOrWhiteSpace(file.ContentType))
            return false;

        return file.ContentType.Equals("image/jpeg", StringComparison.OrdinalIgnoreCase)
            || file.ContentType.Equals("image/png", StringComparison.OrdinalIgnoreCase)
            || file.ContentType.Equals("image/webp", StringComparison.OrdinalIgnoreCase)
            || file.ContentType.Equals("image/gif", StringComparison.OrdinalIgnoreCase)
            || file.ContentType.Equals("image/bmp", StringComparison.OrdinalIgnoreCase)
            || file.ContentType.Equals("image/tiff", StringComparison.OrdinalIgnoreCase);
    }

}
