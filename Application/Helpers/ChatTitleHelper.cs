namespace Cbrain.Application.Helpers
{
    public static class ChatTitleHelper
    {
        public static string BuildFromMessage(string? content)
        {
            var stripped = ChatContentHelper
                .StripMetadataPrefix(content ?? string.Empty)
                .Trim();

            if (string.IsNullOrWhiteSpace(stripped))
                return "Chat";

            var words = stripped
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            return words.Length <= 10
                ? string.Join(" ", words)
                : string.Join(" ", words.Take(10)) + "...";
        }

        public static bool IsDefault(string? title)
        {
            if (string.IsNullOrWhiteSpace(title)) return true;
            return title.StartsWith("Chat ", StringComparison.OrdinalIgnoreCase)
                || string.Equals(title, "Chat", StringComparison.OrdinalIgnoreCase);
        }
    }
}
