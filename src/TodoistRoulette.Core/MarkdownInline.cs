namespace TodoistRoulette.Core;

/// <summary>One run of inline text with its formatting (spec AC9).</summary>
public readonly record struct MarkdownSegment(string Text, bool Bold, bool IsLink, string? Url);

/// <summary>
/// Minimal in-repo inline-markdown parser for Todoist task content: handles <c>**bold**</c> and
/// <c>[text](url)</c> links, leaving everything else as plain text. Intentionally tiny — no
/// external dependency (spec non-goal).
/// </summary>
public static class MarkdownInline
{
    public static IReadOnlyList<MarkdownSegment> Parse(string? content)
    {
        var segments = new List<MarkdownSegment>();
        if (string.IsNullOrEmpty(content))
        {
            return segments;
        }

        var i = 0;
        var plainStart = 0;
        var bold = false;

        void FlushPlain(int end)
        {
            if (end > plainStart)
            {
                segments.Add(new MarkdownSegment(content.Substring(plainStart, end - plainStart), bold, false, null));
            }
        }

        while (i < content.Length)
        {
            // Bold delimiter **
            if (i + 1 < content.Length && content[i] == '*' && content[i + 1] == '*')
            {
                FlushPlain(i);
                bold = !bold;
                i += 2;
                plainStart = i;
                continue;
            }

            // Link [text](url)
            if (content[i] == '[')
            {
                var close = content.IndexOf(']', i + 1);
                if (close > i && close + 1 < content.Length && content[close + 1] == '(')
                {
                    var urlEnd = content.IndexOf(')', close + 2);
                    if (urlEnd > close + 1)
                    {
                        FlushPlain(i);
                        var text = content.Substring(i + 1, close - i - 1);
                        var url = content.Substring(close + 2, urlEnd - close - 2);
                        segments.Add(new MarkdownSegment(text, bold, true, url));
                        i = urlEnd + 1;
                        plainStart = i;
                        continue;
                    }
                }
            }

            i++;
        }

        FlushPlain(content.Length);
        return segments;
    }
}
