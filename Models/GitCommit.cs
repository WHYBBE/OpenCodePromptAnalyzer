namespace PromptAnalyzer.Models;

public class GitCommit
{
    public string Hash { get; set; } = "";
    public string ShortHash { get; set; } = "";
    public string Message { get; set; } = "";
    public DateTime Date { get; set; }
    public string Author { get; set; } = ""
    ;
    public override string ToString() => $"[{ShortHash}] {Message}";
}
