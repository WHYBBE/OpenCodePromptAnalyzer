namespace PromptAnalyzer.Models;

public class DiffLine
{
    public DiffLineType Type { get; set; }
    public string Content { get; set; } = "";
    public int OldLineNumber { get; set; } = -1;
    public int NewLineNumber { get; set; } = -1;
}

public enum DiffLineType
{
    Context,
    Added,
    Removed,
    Header
}
