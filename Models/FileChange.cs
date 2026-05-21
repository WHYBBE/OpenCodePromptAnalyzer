namespace PromptAnalyzer.Models;

public class FileChange
{
    public string FilePath { get; set; } = "";
    public string ChangeType { get; set; } = ""
    ;
    public override string ToString() => $"{ChangeType} {FilePath}";
}
