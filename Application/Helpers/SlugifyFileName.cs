using System.Text;

namespace Cbrain.Application.Helpers
{
    public static class SlugifyFileName
    {
        public static string SlugifyStoredFileName(string originalFileName)
        {
            var nameWithoutExt = Path.GetFileNameWithoutExtension(originalFileName);
            var ext = Path.GetExtension(originalFileName);

            var sb = new StringBuilder();

            foreach (var ch in nameWithoutExt)
            {
                if (char.IsLetterOrDigit(ch))
                {
                    sb.Append(char.ToLowerInvariant(ch));
                }
                else if (char.IsWhiteSpace(ch) || ch == '-' || ch == '_')
                {
                    sb.Append('-'); // normalize separators
                }
                // ignore all other chars
            }

            var slug = sb.ToString().Trim('-');

            if (string.IsNullOrWhiteSpace(slug))
                slug = "file";

            return $"{slug}_{Guid.NewGuid():N}{ext}";
        }
    }
}