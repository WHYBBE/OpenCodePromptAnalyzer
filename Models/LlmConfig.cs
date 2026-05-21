namespace PromptAnalyzer.Models;

public class LlmConfig
{
    public string Endpoint { get; set; } = "https://api.openai.com/v1";
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "gpt-4o-mini";
    public string TargetLanguage { get; set; } = "Chinese";
    public string UiLanguage { get; set; } = "EN";
    public string Theme { get; set; } = "System";
    public string TimeZone { get; set; } = "";
    public string OpenCodePath { get; set; } = "";
}
