using System.Diagnostics;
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
        var args = $"log --format=\"%H|%h|%s|%ai|%an\" -- {string.Join(" ", paths)}";
        var raw = RunGit(args);
        if (string.IsNullOrEmpty(raw)) return [];

        return raw.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line =>
            {
                var parts = line.Split('|', 5);
                return new GitCommit
                {
                    Hash = parts.Length > 0 ? parts[0] : "",
                    ShortHash = parts.Length > 1 ? parts[1] : "",
                    Message = parts.Length > 2 ? parts[2] : "",
                    Date = parts.Length > 3 && DateTime.TryParse(parts[3], out var d) ? d : DateTime.MinValue,
                    Author = parts.Length > 4 ? parts[4] : ""
                };
            })
            .ToList();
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

    public List<FileChange> GetChangedFiles(string fromHash, string toHash)
    {
        var paths = new[]
        {
            "packages/opencode/src/session/prompt/",
            "packages/opencode/src/agent/prompt/",
            "packages/opencode/src/agent/generate.txt",
            "packages/opencode/src/session/system.ts"
        };
        var args = $"diff --name-status {fromHash} {toHash} -- {string.Join(" ", paths)}";
        var raw = RunGit(args);
        if (string.IsNullOrEmpty(raw)) return [];

        return raw.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line =>
            {
                var type = line[..1].Trim();
                var path = line[1..].Trim();
                var changeType = type switch
                {
                    "A" => "Added",
                    "M" => "Modified",
                    "D" => "Deleted",
                    "R" => "Renamed",
                    _ => type
                };
                return new FileChange { FilePath = path, ChangeType = changeType };
            })
            .ToList();
    }

    public string GetCurrentBranch()
    {
        return RunGit("rev-parse --abbrev-ref HEAD");
    }
}
