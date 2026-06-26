using System.Text.RegularExpressions;

namespace Cbrain.Application.Helpers
{
    public static class ChatContentHelper
    {
        private static readonly Regex LeadingJsonRegex =
            new Regex(@"^\s*\{.*?\}", RegexOptions.Singleline | RegexOptions.Compiled);

        public static string StripMetadataPrefix(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return content;

            var match = LeadingJsonRegex.Match(content);
            if (!match.Success)
                return content;

            // Remove the matched prefix
            return content.Substring(match.Length).TrimStart();
        }
    }
}
