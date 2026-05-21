using PromptAnalyzer.Models;

namespace PromptAnalyzer.Services;

public class DiffParser
{
    public static List<DiffLine> Parse(string diffText)
    {
        var lines = new List<DiffLine>();
        if (string.IsNullOrEmpty(diffText)) return lines;

        var rawLines = diffText.Split('\n');
        foreach (var raw in rawLines)
        {
            if (raw.StartsWith("diff --git") || raw.StartsWith("index ") || raw.StartsWith("--- ") || raw.StartsWith("+++ "))
            {
                lines.Add(new DiffLine { Type = DiffLineType.Header, Content = raw });
            }
            else if (raw.StartsWith("@@"))
            {
                lines.Add(new DiffLine { Type = DiffLineType.Header, Content = raw });
            }
            else if (raw.StartsWith("+"))
            {
                lines.Add(new DiffLine { Type = DiffLineType.Added, Content = raw[1..] });
            }
            else if (raw.StartsWith("-"))
            {
                lines.Add(new DiffLine { Type = DiffLineType.Removed, Content = raw[1..] });
            }
            else if (raw.StartsWith(" "))
            {
                lines.Add(new DiffLine { Type = DiffLineType.Context, Content = raw[1..] });
            }
            else
            {
                lines.Add(new DiffLine { Type = DiffLineType.Context, Content = raw });
            }
        }
        return lines;
    }

    public static (int added, int removed) CountChanges(List<DiffLine> lines)
    {
        int added = 0, removed = 0;
        foreach (var line in lines)
        {
            if (line.Type == DiffLineType.Added) added++;
            if (line.Type == DiffLineType.Removed) removed++;
        }
        return (added, removed);
    }
}
