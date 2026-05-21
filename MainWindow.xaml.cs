using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Controls;
using PromptAnalyzer.Models;
using PromptAnalyzer.Services;

#pragma warning disable WPF0001

namespace PromptAnalyzer;

public partial class MainWindow : Window
{
    GitService? _git;
    PromptLoader? _loader;
    List<PromptFile> _allPrompts = [];
    List<GitCommit> _commits = [];
    LlmService _llm = new();
    CancellationTokenSource? _translateCts;
    string _currentOriginalContent = "";

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    void OnLoaded(object sender, RoutedEventArgs e)
    {
        var repoPath = FindRepoPath();
        if (repoPath == null)
        {
            StatusText.Text = "Error: opencode repository not found";
            return;
        }

        _git = new GitService(repoPath);
        _loader = new PromptLoader(repoPath);
        _initialized = true;

        LoadPrompts();
        LoadMapping();
        LoadAgents();
        LoadCommits();
        LoadLlmConfig();

        StatusText.Text = $"Repository: {_git.GetCurrentBranch()} | {_allPrompts.Count} prompt files";
    }

    string? FindRepoPath()
    {
        var dir = AppContext.BaseDirectory;
        for (int i = 0; i < 10; i++)
        {
            var candidate = Path.Combine(dir, "opencode");
            if (Directory.Exists(candidate) && Directory.Exists(Path.Combine(candidate, ".git")))
                return candidate;
            var parent = Directory.GetParent(dir)?.FullName;
            if (parent == null) break;
            dir = parent;
        }
        var fallback = Path.Combine(Environment.CurrentDirectory, "opencode");
        if (Directory.Exists(fallback) && Directory.Exists(Path.Combine(fallback, ".git")))
            return fallback;
        return null;
    }

    void LoadPrompts()
    {
        if (_loader == null) return;
        _allPrompts = [.. _loader.LoadSessionPrompts(), .. _loader.LoadAgentPrompts()];
        var gen = _loader.LoadGeneratePrompt();
        if (gen != null) _allPrompts.Add(gen);

        PromptFileList.ItemsSource = _allPrompts;
        UpdateStats();
    }

    void LoadMapping()
    {
        if (_loader == null) return;
        MappingList.ItemsSource = _loader.GetProviderMappings();
        MappingCodeBox.Text = @"export function provider(model: Provider.Model) {
  if (model.api.id.includes(""gpt-4"") || model.api.id.includes(""o1"") || model.api.id.includes(""o3""))
    return [PROMPT_BEAST]
  if (model.api.id.includes(""gpt"")) {
    if (model.api.id.includes(""codex"")) {
      return [PROMPT_CODEX]
    }
    return [PROMPT_GPT]
  }
  if (model.api.id.includes(""gemini-"")) return [PROMPT_GEMINI]
  if (model.api.id.includes(""claude"")) return [PROMPT_ANTHROPIC]
  if (model.api.id.toLowerCase().includes(""trinity"")) return [PROMPT_TRINITY]
  if (model.api.id.toLowerCase().includes(""kimi"")) return [PROMPT_KIMI]
  return [PROMPT_DEFAULT]
}";
    }

    void LoadAgents()
    {
        if (_loader == null) return;
        AgentList.ItemsSource = _loader.GetAgentDefinitions();
    }

    void LoadCommits()
    {
        if (_git == null) return;
        try
        {
            _commits = _git.GetPromptCommits();
            CommitList.ItemsSource = _commits;
            FromCommitCombo.ItemsSource = _commits;
            ToCommitCombo.ItemsSource = _commits;
            if (_commits.Count > 0)
            {
                FromCommitCombo.SelectedIndex = Math.Min(1, _commits.Count - 1);
                ToCommitCombo.SelectedIndex = 0;
            }
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Git error: {ex.Message}";
        }
    }

    void LoadLlmConfig()
    {
        _llm.ReloadConfig();
        EndpointBox.Text = _llm.Config.Endpoint;
        ModelBox.Text = _llm.Config.Model;
        if (!string.IsNullOrEmpty(_llm.Config.ApiKey))
            ApiKeyBox.Password = _llm.Config.ApiKey;
        TargetLangCombo.SelectedItem = TargetLangCombo.Items.Cast<System.Windows.Controls.ComboBoxItem>()
            .FirstOrDefault(i => i.Content.ToString() == _llm.Config.TargetLanguage)
            ?? TargetLangCombo.Items[0];
    }

    void SaveLlmConfig()
    {
        _llm.Config.Endpoint = EndpointBox.Text.Trim();
        _llm.Config.ApiKey = ApiKeyBox.Password;
        _llm.Config.Model = ModelBox.Text.Trim();
        _llm.Config.TargetLanguage = (TargetLangCombo.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "Chinese";
        _llm.SaveConfig();
    }

    void UpdateStats()
    {
        var sessionCount = _allPrompts.Count(p => p.Category == "Session");
        var agentCount = _allPrompts.Count(p => p.Category == "Agent");
        var totalLines = _allPrompts.Sum(p => p.LineCount);
        var totalChars = _allPrompts.Sum(p => p.CharCount);
        StatsText.Text = $"Session prompts: {sessionCount}\nAgent prompts: {agentCount}\nTotal lines: {totalLines:N0}\nTotal chars: {totalChars:N0}";
    }

    bool _initialized;

    void OnTabChanged(object sender, RoutedEventArgs e)
    {
        if (!_initialized) return;
        PanelPrompts.Visibility = TabPrompts.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelMapping.Visibility = TabMapping.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelAgents.Visibility = TabAgents.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelTimeline.Visibility = TabTimeline.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelDiff.Visibility = TabDiff.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelSettings.Visibility = TabSettings.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    void PromptFileList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (PromptFileList.SelectedItem is not PromptFile file) return;
        _currentOriginalContent = file.Content;
        CompareToggle.IsChecked = false;
        CompareToggle.IsEnabled = false;
        PromptSingleView.Visibility = Visibility.Visible;
        PromptCompareView.Visibility = Visibility.Collapsed;
        PromptContentTitle.Text = $"{file.Name} ({file.Category}) — {file.LineCount} lines, {file.CharCount:N0} chars";
        PromptContentBox.Text = file.Content;
    }

    void CompareToggle_Click(object sender, RoutedEventArgs e)
    {
        if (CompareToggle.IsChecked == true)
        {
            OriginalContentBox.Text = _currentOriginalContent;
            PromptSingleView.Visibility = Visibility.Collapsed;
            PromptCompareView.Visibility = Visibility.Visible;
        }
        else
        {
            PromptSingleView.Visibility = Visibility.Visible;
            PromptCompareView.Visibility = Visibility.Collapsed;
        }
    }

    void CommitList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (CommitList.SelectedItem is not GitCommit commit || _git == null) return;
        CommitDetailTitle.Text = $"[{commit.ShortHash}] {commit.Message}";

        if (_commits.Count < 2) return;
        var prevIndex = _commits.IndexOf(commit) + 1;
        if (prevIndex >= _commits.Count) return;

        var prevCommit = _commits[prevIndex];
        var changes = _git.GetChangedFiles(prevCommit.Hash, commit.Hash);
        ChangedFilesList.ItemsSource = changes;
    }

    void ShowDiffButton_Click(object sender, RoutedEventArgs e)
    {
        if (_git == null) return;
        var fromCommit = FromCommitCombo.SelectedItem as GitCommit;
        var toCommit = ToCommitCombo.SelectedItem as GitCommit;
        if (fromCommit == null || toCommit == null) return;

        DiffLeftTitle.Text = $"[{fromCommit.ShortHash}]";
        DiffRightTitle.Text = $"[{toCommit.ShortHash}]";

        var diff = _git.GetDiff(fromCommit.Hash, toCommit.Hash);
        var lines = DiffParser.Parse(diff);

        var leftLines = new List<string>();
        var rightLines = new List<string>();

        foreach (var line in lines)
        {
            switch (line.Type)
            {
                case DiffLineType.Context:
                    leftLines.Add($"  {line.Content}");
                    rightLines.Add($"  {line.Content}");
                    break;
                case DiffLineType.Removed:
                    leftLines.Add($"- {line.Content}");
                    break;
                case DiffLineType.Added:
                    rightLines.Add($"+ {line.Content}");
                    break;
                case DiffLineType.Header:
                    leftLines.Add(line.Content);
                    rightLines.Add(line.Content);
                    break;
            }
        }

        DiffLeftBox.Text = string.Join("\n", leftLines);
        DiffRightBox.Text = string.Join("\n", rightLines);
    }

    async void TranslateButton_Click(object sender, RoutedEventArgs e)
    {
        if (PromptFileList.SelectedItem is not PromptFile file) return;

        SaveLlmConfig();

        _translateCts?.Cancel();
        _translateCts = new CancellationTokenSource();
        var token = _translateCts.Token;

        TranslateButton.IsEnabled = false;
        StopTranslateButton.Visibility = Visibility.Visible;
        StatusText.Text = $"Translating {file.Name}...";

        var sb = new System.Text.StringBuilder();
        var progress = new Progress<string>(text =>
        {
            Dispatcher.Invoke(() =>
            {
                TranslatedContentBox.Text = text;
                if (CompareToggle.IsChecked == true) return;
                PromptContentBox.Text = text;
            });
        });

        try
        {
            var result = await _llm.TranslateAsync(file.Content, file.Name, progress, token);
            TranslatedContentBox.Text = result;
            PromptContentBox.Text = result;
            CompareToggle.IsEnabled = true;
            OriginalContentBox.Text = _currentOriginalContent;
            StatusText.Text = $"Translation complete: {file.Name}";
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "Translation cancelled";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Translation error: {ex.Message}";
        }
        finally
        {
            TranslateButton.IsEnabled = true;
            StopTranslateButton.Visibility = Visibility.Collapsed;
        }
    }

    void StopTranslateButton_Click(object sender, RoutedEventArgs e)
    {
        _translateCts?.Cancel();
        StatusText.Text = "Translation cancelled";
    }

    void SaveConfigButton_Click(object sender, RoutedEventArgs e)
    {
        SaveLlmConfig();
        ConfigStatusText.Text = "Configuration saved.";
    }

    async void TestConnectionButton_Click(object sender, RoutedEventArgs e)
    {
        SaveLlmConfig();

        ConfigStatusText.Text = "Testing connection...";

        try
        {
            var progress = new Progress<string>();
            var result = await _llm.TranslateAsync("Hello, world!", "test", progress);
            ConfigStatusText.Text = $"Connection OK. Response: {(result.Length > 100 ? result[..100] + "..." : result)}";
        }
        catch (Exception ex)
        {
            ConfigStatusText.Text = $"Connection failed: {ex.Message}";
        }
    }

    void ThemeSelector_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (ThemeSelector.SelectedItem is not System.Windows.Controls.ComboBoxItem item) return;
        Application.Current.ThemeMode = item.Content.ToString() switch
        {
            "Light" => ThemeMode.Light,
            "Dark" => ThemeMode.Dark,
            _ => ThemeMode.System
        };
    }
}

public class DiffLineTypeToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is DiffLineType type)
        {
            return type switch
            {
                DiffLineType.Added => new SolidColorBrush(Color.FromArgb(40, 0, 255, 0)),
                DiffLineType.Removed => new SolidColorBrush(Color.FromArgb(40, 255, 0, 0)),
                _ => Brushes.Transparent
            };
        }
        return Brushes.Transparent;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}

public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is string s)
            return string.IsNullOrEmpty(s) ? Visibility.Collapsed : Visibility.Visible;
        if (value is bool b)
            return b ? Visibility.Visible : Visibility.Collapsed;
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}

public class ChangeTypeToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is string type)
        {
            return type switch
            {
                "Added" => new SolidColorBrush(Color.FromRgb(0x16, 0x8A, 0x4C)),
                "Modified" => new SolidColorBrush(Color.FromRgb(0x4C, 0x6E, 0xA8)),
                "Deleted" => new SolidColorBrush(Color.FromRgb(0xA8, 0x4C, 0x4C)),
                "Renamed" => new SolidColorBrush(Color.FromRgb(0xA8, 0x8A, 0x4C)),
                _ => new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66))
            };
        }
        return Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}
