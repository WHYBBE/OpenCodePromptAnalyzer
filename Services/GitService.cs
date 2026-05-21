using System.Diagnostics;
using System.Text.RegularExpressions;
using PromptAnalyzer.Models;

namespace PromptAnalyzer.Services;

public class GitService
{
    public string RepoPath { get; set; } = "";

    public GitService(string repoPath)
    {
        RepoPath = repoPath;
    }

    string RunGit(string args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "git",
            Arguments = args,
            WorkingDirectory = RepoPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        using var proc = Process.Start(psi)!;
        var output = proc.StandardOutput.ReadToEnd();
        proc.WaitForExit();
        return output.Trim();
    }

    public List<GitCommit> GetPromptCommits()
    {
        var paths = new[]
        {
            "packages/opencode/src/session/prompt/",
            "packages/opencode/src/agent/prompt/",
            "packages/opencode/src/agent/generate.txt",
            "packages/opencode/src/session/system.ts"
        };
        var args = $"log --format=\"COMMIT_START%n%H|%h|%s|%ai|%an\" --name-status -- {string.Join(" ", paths)}";
        var raw = RunGit(args);
        if (string.IsNullOrEmpty(raw)) return [];

        var result = new List<GitCommit>();
        GitCommit? current = null;

        foreach (var line in raw.Split('\n'))
        {
            var trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed)) continue;

            if (trimmed == "COMMIT_START")
            {
                if (current != null) result.Add(current);
                current = null;
                continue;
            }

            if (current == null)
            {
                var parts = trimmed.Split('|', 5);
                var dateStr = parts.Length > 3 ? parts[3] : "";
                DateTimeOffset date = DateTimeOffset.TryParse(dateStr, out var d) ? d : DateTimeOffset.MinValue;
                current = new GitCommit
                {
                    Hash = parts.Length > 0 ? parts[0] : "",
                    ShortHash = parts.Length > 1 ? parts[1] : "",
                    Message = parts.Length > 2 ? parts[2] : "",
                    Date = date,
                    Author = parts.Length > 4 ? parts[4] : "",
                    ChangedFiles = []
                };
                continue;
            }

            if (trimmed.Length > 1 && char.IsLetter(trimmed[0]))
            {
                var filePath = trimmed[1..].Trim();
                current.ChangedFiles.Add(filePath);
            }
        }

        if (current != null) result.Add(current);
        return result;
    }

    public string GetFileContent(string commitHash, string filePath)
    {
        return RunGit($"show {commitHash}:{filePath}");
    }

    public string GetDiff(string fromHash, string toHash, string? filePath = null)
    {
        var pathArg = filePath != null ? $" -- \"{filePath}\"" : "";
        return RunGit($"diff {fromHash} {toHash}{pathArg}");
    }

    public string GetCurrentBranch()
    {
        return RunGit("rev-parse --abbrev-ref HEAD");
    }
}
