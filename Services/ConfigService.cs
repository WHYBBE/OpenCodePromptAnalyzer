using System.IO;
using System.Text.Json;
using PromptAnalyzer.Models;

namespace PromptAnalyzer.Services;

public class ConfigService
{
    static readonly string ConfigPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PromptAnalyzer", "config.json");

    public LlmConfig Load()
    {
        if (!File.Exists(ConfigPath)) return new LlmConfig();
        try
        {
            var json = File.ReadAllText(ConfigPath);
            return JsonSerializer.Deserialize<LlmConfig>(json) ?? new LlmConfig();
        }
        catch
        {
            return new LlmConfig();
        }
    }

    public void Save(LlmConfig config)
    {
        var dir = Path.GetDirectoryName(ConfigPath)!;
        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
        var options = new JsonSerializerOptions { WriteIndented = true };
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(config, options));
    }
}
