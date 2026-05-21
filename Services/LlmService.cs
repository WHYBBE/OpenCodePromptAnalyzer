using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using PromptAnalyzer.Models;

namespace PromptAnalyzer.Services;

public class LlmService
{
    readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(120) };
    readonly ConfigService _configService = new();

    public LlmConfig Config { get; private set; } = new();
    public bool IsRunning { get; private set; }

    public void ReloadConfig()
    {
        Config = _configService.Load();
    }

    public void SaveConfig()
    {
        _configService.Save(Config);
    }

    public async Task<string> TranslateAsync(string promptContent, string promptName, IProgress<string> progress, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(Config.ApiKey))
            return "[Error] Please configure API Key in Settings tab first.";

        IsRunning = true;
        var result = new StringBuilder();

        var systemPrompt = $"You are a professional translator. Translate the following system prompt content into {Config.TargetLanguage}. " +
                           "Preserve all formatting, code blocks, XML/HTML tags, and special markers exactly as-is. " +
                           "Only translate the natural language parts. Do not add any preamble or explanation.";

        var userPrompt = $"The following is a system prompt named \"{promptName}\" used in an AI coding assistant called OpenCode:\n\n{promptContent}";

        var body = new
        {
            model = Config.Model,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            },
            stream = true
        };

        var url = Config.Endpoint.TrimEnd('/') + "/chat/completions";

        var req = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
        };
        req.Headers.Add("Authorization", $"Bearer {Config.ApiKey}");

        HttpResponseMessage resp;
        try
        {
            resp = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            resp.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            IsRunning = false;
            return $"[Error] Request failed: {ex.Message}";
        }

        using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);

        while (true)
        {
            ct.ThrowIfCancellationRequested();
            var line = await reader.ReadLineAsync(ct);
            if (line == null) break;
            if (string.IsNullOrEmpty(line)) continue;
            if (!line.StartsWith("data: ")) continue;
            var data = line[6..];
            if (data == "[DONE]") break;

            try
            {
                using var doc = JsonDocument.Parse(data);
                var delta = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("delta");
                if (delta.TryGetProperty("content", out var contentEl))
                {
                    var chunk = contentEl.GetString() ?? "";
                    if (!string.IsNullOrEmpty(chunk))
                    {
                        result.Append(chunk);
                        progress.Report(result.ToString());
                    }
                }
            }
            catch
            {
            }
        }

        IsRunning = false;
        return result.ToString();
    }
}
