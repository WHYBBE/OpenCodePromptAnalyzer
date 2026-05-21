namespace PromptAnalyzer.Models;

public class PromptFile
{
    public string Name { get; set; } = "";
    public string RelativePath { get; set; } = "";
    public string FullPath { get; set; } = "";
    public string Category { get; set; } = "";
    public string Content { get; set; } = "";
    public int LineCount { get; set; }
    public int CharCount { get; set; }
}
