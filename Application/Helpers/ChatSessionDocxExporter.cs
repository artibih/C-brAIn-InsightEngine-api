using System.Text.Json;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace Cbrain.Application.Helpers
{
    public static class ChatSessionDocxExporter
    {
        public static byte[] Export(
            string title,
            Guid sessionId,
            DateTime createdAt,
            IEnumerable<ChatMessageExportItem> messages)
        {
            using var ms = new MemoryStream();

            using (var doc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document, true))
            {
                var mainPart = doc.AddMainDocumentPart();
                mainPart.Document = new Document(new Body());
                var body = mainPart.Document.Body!;

                ApplyBasicPageSetup(body);

                // Title + meta
                body.Append(Para(title, bold: true, fontSize: "36", isHeading: true, after: 180));
                body.Append(Para($"Session ID: {sessionId}", fontSize: "20", after: 60));
                body.Append(Para($"Created: {createdAt:u}", fontSize: "20", after: 60));
                body.Append(Spacer(240));

                foreach (var m in messages)
                {
                    AppendMessageBlock(body, m.Role, m.CreatedAt, m.Content);
                }

                mainPart.Document.Save();
            }

            return ms.ToArray();
        }
        public sealed record ChatMessageExportItem(string Role, DateTime CreatedAt, string Content);

        private static void AppendMessageBlock(Body body, string roleRaw, DateTime createdAt, string content)
        {
            var role = (roleRaw ?? "unknown").Trim().ToLowerInvariant();
            var header = $"{role.ToUpperInvariant()}  •  {createdAt:u}";

            body.Append(Para(header, bold: true, fontSize: "22", before: 160, after: 80));

            if (TryParseEvalJson(content, out var eval, out var tailText))
            {
                AppendEvaluationReport(body, eval);

                if (!string.IsNullOrWhiteSpace(tailText))
                {
                    body.Append(Para("Summary", bold: true, fontSize: "24", isHeading: true, after: 60));
                    AppendPlainText(body, tailText);
                }

                body.Append(Spacer(180));
                return;
            }


            AppendPlainText(body, content);

            body.Append(Spacer(180));
        }

        private static void AppendPlainText(Body body, string content)
        {
            foreach (var line in SplitIntoLines(content))
            {
                var t = line.TrimEnd();

                if (string.IsNullOrWhiteSpace(t))
                {
                    body.Append(Spacer(80));
                    continue;
                }

                if (LooksLikeLabelHeading(t))
                {
                    body.Append(Para(t, bold: true, fontSize: "22", isHeading: true, after: 40));
                    continue;
                }

                if (IsBulletLine(t, out var bulletText))
                {
                    body.Append(Para($"• {bulletText}", fontSize: "22", after: 40, leftIndentTwips: 360));
                    continue;
                }

                body.Append(Para(t, fontSize: "22", after: 60));
            }
        }

        private static void AppendEvaluationReport(Body body, EvalDoc eval)
        {
            body.Append(Para("Evaluation Report", bold: true, fontSize: "28", isHeading: true, after: 140));

            if (!string.IsNullOrWhiteSpace(eval.Type))
                body.Append(Para($"Type: {eval.Type}", fontSize: "22", after: 120));

            foreach (var r in eval.OriginalResponses)
            {
                var provider = string.IsNullOrWhiteSpace(r.Provider) ? "PROVIDER" : r.Provider.Trim().ToUpperInvariant();
                body.Append(Para(provider, bold: true, fontSize: "24", isHeading: true, after: 80));

                foreach (var line in SplitIntoLines(r.Response ?? ""))
                {
                    var t = line.TrimEnd();

                    if (string.IsNullOrWhiteSpace(t))
                    {
                        body.Append(Spacer(60));
                        continue;
                    }

                    if (LooksLikeLabelHeading(t))
                    {
                        body.Append(Para(t, bold: true, fontSize: "22", after: 40));
                        continue;
                    }

                    if (IsBulletLine(t, out var bulletText))
                    {
                        body.Append(Para($"• {bulletText}", fontSize: "22", after: 40, leftIndentTwips: 360));
                        continue;
                    }

                    body.Append(Para(t, fontSize: "22", after: 60));
                }

                body.Append(Spacer(140));
            }
        }

        private sealed class EvalDoc
        {
            public string? Type { get; set; }
            public List<EvalResponse> OriginalResponses { get; set; } = new();
        }

        private sealed class EvalResponse
        {
            public string Provider { get; set; } = "";
            public string Response { get; set; } = "";
        }

        private static bool TryParseEvalJson(string content, out EvalDoc doc, out string tailText)
        {
            doc = new EvalDoc();
            tailText = "";

            if (string.IsNullOrWhiteSpace(content)) return false;

            var trimmed = content.TrimStart();
            if (!trimmed.StartsWith("{")) return false;
            if (!trimmed.Contains("\"originalResponses\"", StringComparison.OrdinalIgnoreCase)) return false;

            if (!TryExtractFirstJsonObject(trimmed, out var jsonText))
                return false;

            var idx = trimmed.IndexOf(jsonText, StringComparison.Ordinal);
            if (idx >= 0)
            {
                var after = trimmed.Substring(idx + jsonText.Length);
                tailText = after?.Trim();
            }

            try
            {
                using var json = JsonDocument.Parse(jsonText);
                var root = json.RootElement;

                doc.Type = root.TryGetProperty("type", out var typeEl) ? typeEl.GetString() : null;

                if (!root.TryGetProperty("originalResponses", out var orig))
                    return false;

                if (orig.ValueKind == JsonValueKind.Array)
                {
                    doc.OriginalResponses =
                        JsonSerializer.Deserialize<List<EvalResponse>>(orig.GetRawText(), s_jsonOptions)
                        ?? new List<EvalResponse>();
                }
                else if (orig.ValueKind == JsonValueKind.String)
                {
                    var inner = orig.GetString() ?? "[]";
                    doc.OriginalResponses =
                        JsonSerializer.Deserialize<List<EvalResponse>>(orig.GetRawText(), s_jsonOptions)
                        ?? new List<EvalResponse>();
                }

                return doc.OriginalResponses.Count > 0;
            }
            catch
            {
                return false;
            }
        }
        private static readonly JsonSerializerOptions s_jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

    private static bool TryExtractFirstJsonObject(string text, out string json)
        {
            json = "";

            int depth = 0;
            bool inString = false;
            bool escape = false;
            int start = -1;

            for (int i = 0; i < text.Length; i++)
            {
                var c = text[i];

                if (escape)
                {
                    escape = false;
                    continue;
                }

                if (c == '\\' && inString)
                {
                    escape = true;
                    continue;
                }

                if (c == '"')
                {
                    inString = !inString;
                    continue;
                }

                if (inString) continue;

                if (c == '{')
                {
                    if (depth == 0) start = i;
                    depth++;
                }
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0 && start >= 0)
                    {
                        json = text.Substring(start, i - start + 1);
                        return true;
                    }
                    if (depth < 0) return false;
                }
            }

            return false;
        }


        private static void ApplyBasicPageSetup(Body body)
        {
            // Add margins at end of body
            var sectionProps = new SectionProperties(
                new PageMargin
                {
                    Top = 720,    
                    Bottom = 720,
                    Left = 900,   
                    Right = 900
                }
            );

            body.Append(sectionProps);
        }

        private static Paragraph Para(
            string text,
            bool bold = false,
            string fontSize = "22",
            bool isHeading = false,
            int before = 0,
            int after = 120,
            int leftIndentTwips = 0)
        {
            var runProps = new RunProperties(
                new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" },
                new FontSize { Val = fontSize }
            );

            if (bold) runProps.Append(new Bold());

            var run = new Run(runProps, new Text(text ?? "") { Space = SpaceProcessingModeValues.Preserve });

            var spacing = new SpacingBetweenLines
            {
                Before = before.ToString(),
                After = after.ToString(),
                Line = "276", 
                LineRule = LineSpacingRuleValues.Auto
            };

            if (isHeading)
            {
                spacing.Before = Math.Max(before, 240).ToString();
                spacing.After = Math.Max(after, 120).ToString();
            }

            var paraProps = new ParagraphProperties(spacing);

            if (leftIndentTwips > 0)
            {
                paraProps.Append(new Indentation { Left = leftIndentTwips.ToString() });
            }

            return new Paragraph(paraProps, run);
        }

        private static Paragraph Spacer(int after) => Para("", after: after);

       
        private static IEnumerable<string> SplitIntoLines(string content)
        {
            var normalized = (content ?? "")
                .Replace("\r\n", "\n")
                .Replace("\r", "\n");

            return normalized.Split('\n');
        }

        private static bool LooksLikeLabelHeading(string text)
        {
            return text.EndsWith(":") && text.Length <= 40 && !text.Contains("http", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsBulletLine(string text, out string bulletText)
        {
            bulletText = "";
            if (text.StartsWith("- "))
            {
                bulletText = text.Substring(2).TrimStart();
                return true;
            }
            if (text.StartsWith("• "))
            {
                bulletText = text.Substring(2).TrimStart();
                return true;
            }
            return false;
        }
    }
}
