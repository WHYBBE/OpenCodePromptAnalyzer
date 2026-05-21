using System.IO;
using PromptAnalyzer.Models;

namespace PromptAnalyzer.Services;

public class PromptLoader
{
    public string RepoPath { get; set; }

    static readonly string[] SessionPromptFiles =
    [
        "anthropic.txt", "default.txt", "beast.txt", "gemini.txt",
        "gpt.txt", "kimi.txt", "codex.txt", "trinity.txt",
        "copilot-gpt-5.txt", "plan.txt", "plan-mode.txt",
        "plan-reminder-anthropic.txt", "build-switch.txt", "max-steps.txt"
    ];

    static readonly string[] AgentPromptFiles =
    [
        "explore.txt", "compaction.txt", "title.txt", "summary.txt", "scout.txt"
    ];

    static readonly (string Pattern, string PromptFile, string Description, string MatchType)[] ProviderMappings =
    [
        ("gpt-4 / o1 / o3", "beast.txt", "GPT-4, o1, o3 models (reasoning)", "includes"),
        ("gpt / codex", "codex.txt", "GPT Codex models", "includes"),
        ("gpt (other)", "gpt.txt", "Other GPT models", "includes"),
        ("gemini-", "gemini.txt", "Google Gemini models", "includes"),
        ("claude", "anthropic.txt", "Anthropic Claude models", "includes"),
        ("trinity", "trinity.txt", "Trinity models (case-insensitive)", "includes (i)"),
        ("kimi", "kimi.txt", "Kimi models (case-insensitive)", "includes (i)"),
        ("default", "default.txt", "All other providers", "fallback"),
    ];

    static readonly (string Name, string Description, string Mode, string PromptFile, bool Hidden)[] AgentDefinitions =
    [
        ("build", "The default agent. Executes tools based on configured permissions.", "primary", "", false),
        ("plan", "Plan mode. Disallows all edit tools.", "primary", "", false),
        ("general", "General-purpose agent for researching complex questions and executing multi-step tasks.", "subagent", "", false),
        ("explore", "Fast agent specialized for exploring codebases.", "subagent", "explore.txt", false),
        ("scout", "Docs and dependency-source specialist.", "subagent", "scout.txt", false),
        ("compaction", "Anchored context summarization assistant.", "primary", "compaction.txt", true),
        ("title", "Title generator.", "primary", "title.txt", true),
        ("summary", "Conversation summary agent.", "primary", "summary.txt", true),
    ];

    public static readonly string[] AllPromptRelativePaths =
    [
        .. SessionPromptFiles.Select(f => $"packages/opencode/src/session/prompt/{f}"),
        .. AgentPromptFiles.Select(f => $"packages/opencode/src/agent/prompt/{f}"),
        "packages/opencode/src/agent/generate.txt"
    ];

    public PromptLoader(string repoPath)
    {
        RepoPath = repoPath;
    }

    public List<PromptFile> LoadSessionPrompts()
    {
        var baseDir = Path.Combine(RepoPath, "packages", "opencode", "src", "session", "prompt");
        return LoadPrompts(baseDir, SessionPromptFiles, "Session");
    }

    public List<PromptFile> LoadAgentPrompts()
    {
        var baseDir = Path.Combine(RepoPath, "packages", "opencode", "src", "agent", "prompt");
        return LoadPrompts(baseDir, AgentPromptFiles, "Agent");
    }

    public PromptFile? LoadGeneratePrompt()
    {
        var filePath = Path.Combine(RepoPath, "packages", "opencode", "src", "agent", "generate.txt");
        if (!File.Exists(filePath)) return null;
        var content = File.ReadAllText(filePath);
        return new PromptFile
        {
            Name = "generate.txt",
            RelativePath = "packages/opencode/src/agent/generate.txt",
            FullPath = filePath,
            Category = "Agent Generator",
            Content = content,
            LineCount = content.Count(c => c == '\n') + 1,
            CharCount = content.Length
        };
    }

    List<PromptFile> LoadPrompts(string baseDir, string[] files, string category)
    {
        var result = new List<PromptFile>();
        if (!Directory.Exists(baseDir)) return result;

        foreach (var file in files)
        {
            var fullPath = Path.Combine(baseDir, file);
            if (!File.Exists(fullPath)) continue;
            var content = File.ReadAllText(fullPath);
            var relPath = $"packages/opencode/src/{category.ToLower()}/prompt/{file}";
            result.Add(new PromptFile
            {
                Name = file,
                RelativePath = relPath,
                FullPath = fullPath,
                Category = category,
                Content = content,
                LineCount = content.Count(c => c == '\n') + 1,
                CharCount = content.Length
            });
        }
        return result;
    }

    public List<ProviderMapping> GetProviderMappings()
    {
        return ProviderMappings
            .Select(m => new ProviderMapping
            {
                Pattern = m.Pattern,
                PromptFile = m.PromptFile,
                Description = m.Description,
                MatchType = m.MatchType
            })
            .ToList();
    }

    public List<AgentInfo> GetAgentDefinitions()
    {
        return AgentDefinitions
            .Select(a => new AgentInfo
            {
                Name = a.Name,
                Description = a.Description,
                Mode = a.Mode,
                PromptFile = string.IsNullOrEmpty(a.PromptFile) ? null : a.PromptFile,
                IsHidden = a.Hidden
            })
            .ToList();
    }
}
