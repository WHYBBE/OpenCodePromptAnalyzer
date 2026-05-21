namespace PromptAnalyzer.Models;

public class PromptFilePath
{
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public string FullPath { get; set; } = ""
    ;
    public string DisplayName => string.IsNullOrEmpty(Path) ? Name : $"{Name}  ({Path})";
    public override string ToString() => DisplayName;
}
