namespace Cbrain.Application.Helpers
{
    public static class SupportedFileTypes
    {
        public static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".xlsx", ".xls", ".csv",
            ".docx",
            ".pptx",
            ".pdf",
            ".zip", ".tex",
            ".jpg", ".jpeg", ".png", ".gif", ".webp",
            ".mp4", ".mov", ".avi", ".mkv", ".webm"
        };

        public static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "application/vnd.ms-excel",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            "application/pdf",
            "application/zip", "application/x-zip-compressed",
            "application/x-tex", "application/x-latex", "text/x-tex",
            "image/jpeg", "image/png", "image/gif", "image/webp",
            "video/mp4", "video/quicktime", "video/x-msvideo",
            "video/x-matroska", "video/webm"
        };

        public static bool IsSupported(IFormFile file, out string? reason)
        {
            reason = null;

            if (file == null)
            {
                reason = "File is missing.";
                return false;
            }

            if (file.Length == 0)
            {
                reason = "File is empty.";
                return false;
            }

            var extension = Path.GetExtension(file.FileName);

            if (!AllowedExtensions.Contains(extension))
            {
                reason = $"Extension '{extension}' is not supported.";
                return false;
            }

            return true;
        }

    }
}
