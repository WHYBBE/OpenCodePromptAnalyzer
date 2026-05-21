namespace PromptAnalyzer.Models;

public class AgentInfo
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string Mode { get; set; } = "";
    public string? PromptFile { get; set; }
    public string? PromptContent { get; set; }
    public bool IsHidden { get; set; }
    public string Color { get; set; } = "";
}
