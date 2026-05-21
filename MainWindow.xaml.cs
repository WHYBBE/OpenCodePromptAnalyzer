using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using PromptAnalyzer.Models;
using PromptAnalyzer.Services;

using WinForms = System.Windows.Forms;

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
    I18N _i18n = new();
    GitCommit? _selectedCommitForDiff;
    GitCommit? _selectedParentForDiff;
    TimeInfo _currentTimeZone = new();

    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    void OnLoaded(object sender, RoutedEventArgs e)
    {
        LoadLlmConfig();

        var repoPath = ResolveRepoPath();
        if (repoPath == null)
        {
            var dialog = new RepoPickerDialog(_i18n, _llm.Config.OpenCodePath);
            if (dialog.ShowDialog() != true)
            {
                Close();
                return;
            }
            repoPath = dialog.SelectedPath ?? "";
            _llm.Config.OpenCodePath = repoPath;
            _llm.SaveConfig();
        }

        if (!ValidateRepoPath(repoPath))
        {
            System.Windows.MessageBox.Show(_i18n["RepoPicker.InvalidOnStart"], "OpenCode Prompt Analyzer",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            var dialog = new RepoPickerDialog(_i18n, repoPath);
            if (dialog.ShowDialog() != true)
            {
                Close();
                return;
            }
            repoPath = dialog.SelectedPath ?? "";
            _llm.Config.OpenCodePath = repoPath;
            _llm.SaveConfig();
        }

        InitRepo(repoPath);
    }

    string? ResolveRepoPath()
    {
        var configPath = _llm.Config.OpenCodePath;
        if (!string.IsNullOrEmpty(configPath) && ValidateRepoPath(configPath))
            return configPath;

        var autoPath = FindRepoPath();
        if (autoPath != null)
        {
            _llm.Config.OpenCodePath = autoPath;
            return autoPath;
        }

        return null;
    }

    static bool ValidateRepoPath(string? path)
    {
        if (string.IsNullOrEmpty(path)) return false;
        if (!Directory.Exists(path)) return false;
        if (!Directory.Exists(Path.Combine(path, ".git"))) return false;
        if (!Directory.Exists(Path.Combine(path, "packages", "opencode"))) return false;
        return true;
    }

    void InitRepo(string repoPath)
    {
        _git = new GitService(repoPath);
        _loader = new PromptLoader(repoPath);
        _initialized = true;

        RepoPathDisplay.Text = repoPath;
        LoadPrompts();
        LoadMapping();
        LoadAgents();
        LoadCommits();
        LoadTimelineFileFilter();

        StatusText.Text = $"{_i18n["Ready"]} | {_git.GetCurrentBranch()} | {_allPrompts.Count} prompt files";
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
        TargetLangCombo.SelectedItem = TargetLangCombo.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(i => i.Content.ToString() == _llm.Config.TargetLanguage)
            ?? TargetLangCombo.Items[0];
        ThemeSelector.SelectedItem = ThemeSelector.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(i => i.Content.ToString() == _llm.Config.Theme)
            ?? ThemeSelector.Items[0];
        UiLangCombo.SelectedItem = UiLangCombo.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(i => i.Content.ToString() == (_llm.Config.UiLanguage == "ZH" ? "中文" : "English"))
            ?? UiLangCombo.Items[0];

        LoadTimeZones();
        ApplyTheme(_llm.Config.Theme);
        _i18n.Current = _llm.Config.UiLanguage == "ZH" ? I18N.Lang.ZH : I18N.Lang.EN;
        ApplyTimeZone(_llm.Config.TimeZone);
        ApplyLanguage();
    }

    void LoadTimeZones()
    {
        var zones = TimeZoneInfo.GetSystemTimeZones()
            .Select(tz => new ComboBoxItem
            {
                Content = $"{tz.DisplayName}",
                Tag = tz.Id
            })
            .ToList();
        TimeZoneCombo.ItemsSource = zones;
    }

    void ApplyTimeZone(string tzId)
    {
        _currentTimeZone = string.IsNullOrEmpty(tzId) ? new TimeInfo() : TimeInfo.FromId(tzId);
        TimeZoneCombo.SelectedItem = TimeZoneCombo.Items.Cast<ComboBoxItem>()
            .FirstOrDefault(i => (string?)i.Tag == _currentTimeZone.Id)
            ?? TimeZoneCombo.Items.Cast<ComboBoxItem>()
                .FirstOrDefault(i => (string?)i.Tag == TimeZoneInfo.Local.Id)
            ?? TimeZoneCombo.Items[0];
        foreach (var commit in _commits)
            commit.ApplyTimeZone(_currentTimeZone);
        CommitList.ItemsSource = null;
        CommitList.ItemsSource = _commits;
    }

    void SaveLlmConfig()
    {
        if (_llm == null) return;
        _llm.Config.Endpoint = EndpointBox.Text.Trim();
        _llm.Config.ApiKey = ApiKeyBox.Password;
        _llm.Config.Model = ModelBox.Text.Trim();
        _llm.Config.TargetLanguage = (TargetLangCombo.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "Chinese";
        _llm.Config.Theme = (ThemeSelector.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "System";
        _llm.Config.UiLanguage = (UiLangCombo.SelectedItem as ComboBoxItem)?.Content.ToString() == "中文" ? "ZH" : "EN";
        _llm.Config.TimeZone = (TimeZoneCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? TimeZoneInfo.Local.Id;
        _llm.SaveConfig();
    }

    void ApplyTheme(string theme)
    {
        System.Windows.Application.Current.ThemeMode = theme switch
        {
            "Light" => ThemeMode.Light,
            "Dark" => ThemeMode.Dark,
            _ => ThemeMode.System
        };
    }

    void ApplyLanguage()
    {
        var t = _i18n;
        AppTitle.Text = t["App.Title"];
        NavPrompts.Text = t["Nav.Prompts"];
        NavMapping.Text = t["Nav.Mapping"];
        NavAgents.Text = t["Nav.Agents"];
        NavTimeline.Text = t["Nav.Timeline"];
        NavSettings.Text = t["Nav.Settings"];
        StatsTitle.Text = t["Stats.Title"];
        CompareLabel.Text = t["Prompt.Compare"];
        TranslateLabel.Text = t["Prompt.Translate"];
        StopLabel.Text = t["Prompt.Stop"];
        OriginalLabel.Text = t["Prompt.Original"];
        TranslatedLabel.Text = t["Prompt.Translated"];
        MappingTitle.Text = t["Mapping.Title"];
        MappingDesc.Text = t["Mapping.Desc"];
        MappingLogicTitle.Text = t["Mapping.LogicTitle"];
        AgentsTitle.Text = t["Agents.Title"];
        AgentsDesc.Text = t["Agents.Desc"];
        DiffLeftLabel.Text = t["Timeline.Before"];
        DiffRightLabel.Text = t["Timeline.After"];
        SettingsRepoTitle.Text = t["Settings.RepoPath"];
        SettingsRepoDesc.Text = t["Settings.RepoPathDesc"];
        ChangeRepoLabel.Text = t["Settings.ChangeRepo"];
        SettingsLlmTitle.Text = t["Settings.LlmTitle"];
        SettingsLlmDesc.Text = t["Settings.LlmDesc"];
        SettingsEndpointLabel.Text = t["Settings.Endpoint"];
        SettingsApiKeyLabel.Text = t["Settings.ApiKey"];
        SettingsModelLabel.Text = t["Settings.Model"];
        SettingsTargetLangLabel.Text = t["Settings.TargetLang"];
        SettingsThemeLabel.Text = t["Settings.Theme"];
        SettingsLangLabel.Text = t["Settings.Language"];
        SettingsTimeZoneLabel.Text = t["Settings.TimeZone"];
        SaveConfigLabel.Text = t["Settings.Save"];
        TestConnLabel.Text = t["Settings.TestConn"];
        UpdateStats();
    }

    void UpdateStats()
    {
        var t = _i18n;
        var sessionCount = _allPrompts.Count(p => p.Category == "Session");
        var agentCount = _allPrompts.Count(p => p.Category == "Agent");
        var totalLines = _allPrompts.Sum(p => p.LineCount);
        var totalChars = _allPrompts.Sum(p => p.CharCount);
        StatsText.Text = $"{t["Stats.Session"]}: {sessionCount}\n{t["Stats.Agent"]}: {agentCount}\n{t["Stats.Lines"]}: {totalLines:N0}\n{t["Stats.Chars"]}: {totalChars:N0}";
    }

    bool _initialized;

    void OnTabChanged(object sender, RoutedEventArgs e)
    {
        if (!_initialized) return;
        PanelPrompts.Visibility = TabPrompts.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelMapping.Visibility = TabMapping.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelAgents.Visibility = TabAgents.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelTimeline.Visibility = TabTimeline.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PanelSettings.Visibility = TabSettings.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    void PromptFileList_SelectionChanged(object sender, SelectionChangedEventArgs e)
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

    void LoadTimelineFileFilter()
    {
        TimelineFileFilter.Items.Clear();

        TimelineFileFilter.Items.Add(new ComboBoxItem { Content = _i18n["Timeline.AllFiles"] });

        foreach (var p in PromptLoader.AllPromptRelativePaths)
        {
            var fileName = System.IO.Path.GetFileName(p);
            var dir = System.IO.Path.GetDirectoryName(p)?.Replace("packages/opencode/src/", "") ?? "";
            var display = string.IsNullOrEmpty(dir) ? fileName : $"{fileName}  ({dir})";
            TimelineFileFilter.Items.Add(new ComboBoxItem { Content = display });
        }

        TimelineFileFilter.SelectedIndex = 0;
    }

    bool IsFilterAllFiles => TimelineFileFilter.SelectedIndex <= 0;

    string GetFilterFullPath()
    {
        if (IsFilterAllFiles) return "";
        var idx = TimelineFileFilter.SelectedIndex - 1;
        if (idx >= 0 && idx < PromptLoader.AllPromptRelativePaths.Length)
            return PromptLoader.AllPromptRelativePaths[idx];
        return "";
    }

    void TimelineFileFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initialized) return;

        var filtered = IsFilterAllFiles
            ? _commits
            : _commits.Where(c => c.ChangedFiles.Any(f => f == GetFilterFullPath() || f.EndsWith("/" + GetFilterFullPath()))).ToList();

        CommitList.ItemsSource = filtered;
        _filteredCommits = filtered;
    }

    List<GitCommit> _filteredCommits = [];

    void CommitList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (CommitList.SelectedItem is not GitCommit commit || _git == null) return;
        CommitDetailTitle.Text = $"[{commit.ShortHash}] {commit.Message}";

        var fullPath = GetFilterFullPath();
        var allFiles = IsFilterAllFiles;

        var parentIdx = _commits.IndexOf(commit) + 1;
        _selectedCommitForDiff = parentIdx < _commits.Count ? commit : null;
        _selectedParentForDiff = parentIdx < _commits.Count ? _commits[parentIdx] : null;

        if (_selectedCommitForDiff == null || _selectedParentForDiff == null) return;

        string filePath;
        if (allFiles)
        {
            var promptPaths = PromptLoader.AllPromptRelativePaths;
            var relevant = commit.ChangedFiles
                .FirstOrDefault(f => promptPaths.Any(p => f == p || f.EndsWith("/" + p)));
            filePath = relevant ?? promptPaths.First();
        }
        else
        {
            filePath = fullPath;
        }

        var before = _git.GetFileContent(_selectedParentForDiff.Hash, filePath);
        var after = _git.GetFileContent(_selectedCommitForDiff.Hash, filePath);
        DiffLeftBox.Text = string.IsNullOrEmpty(before) ? $"(file did not exist at [{_selectedParentForDiff.ShortHash}])" : before;
        DiffRightBox.Text = string.IsNullOrEmpty(after) ? $"(file deleted at [{_selectedCommitForDiff.ShortHash}])" : after;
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
        StatusText.Text = $"{_i18n["Translating"]} {file.Name}...";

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
            StatusText.Text = $"{_i18n["TranslateComplete"]} {file.Name}";
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = _i18n["TranslateCancelled"];
        }
        catch (Exception ex)
        {
            StatusText.Text = $"{_i18n["TranslateError"]} {ex.Message}";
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
        StatusText.Text = _i18n["TranslateCancelled"];
    }

    void ChangeRepoButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new RepoPickerDialog(_i18n, _llm.Config.OpenCodePath);
        if (dialog.ShowDialog() == true && dialog.SelectedPath != null)
        {
            _llm.Config.OpenCodePath = dialog.SelectedPath;
            _llm.SaveConfig();

            _initialized = false;
            InitRepo(dialog.SelectedPath);
        }
    }

    void SaveConfigButton_Click(object sender, RoutedEventArgs e)
    {
        SaveLlmConfig();
        ConfigStatusText.Text = _i18n["Settings.Saved"];
    }

    async void TestConnectionButton_Click(object sender, RoutedEventArgs e)
    {
        SaveLlmConfig();
        ConfigStatusText.Text = _i18n["Settings.Testing"];
        try
        {
            var progress = new Progress<string>();
            var result = await _llm.TranslateAsync("Hello, world!", "test", progress);
            ConfigStatusText.Text = $"{_i18n["Settings.ConnOk"]} {(result.Length > 100 ? result[..100] + "..." : result)}";
        }
        catch (Exception ex)
        {
            ConfigStatusText.Text = $"{_i18n["Settings.ConnFail"]} {ex.Message}";
        }
    }

    void ThemeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ThemeSelector.SelectedItem is not ComboBoxItem item) return;
        var theme = item.Content.ToString() ?? "System";
        ApplyTheme(theme);
        if (_initialized) SaveLlmConfig();
    }

    void UiLangCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (UiLangCombo.SelectedItem is not ComboBoxItem item || !_initialized) return;
        _i18n.Current = item.Content.ToString() == "中文" ? I18N.Lang.ZH : I18N.Lang.EN;
        SaveLlmConfig();
        ApplyLanguage();
    }

    void TimeZoneCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!_initialized) return;
        var tzId = (TimeZoneCombo.SelectedItem as ComboBoxItem)?.Tag as string;
        ApplyTimeZone(tzId ?? "");
        SaveLlmConfig();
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
                DiffLineType.Added => new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 0, 255, 0)),
                DiffLineType.Removed => new SolidColorBrush(System.Windows.Media.Color.FromArgb(40, 255, 0, 0)),
                _ => System.Windows.Media.Brushes.Transparent
            };
        }
        return System.Windows.Media.Brushes.Transparent;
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
                "Added" => new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x16, 0x8A, 0x4C)),
                "Modified" => new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x4C, 0x6E, 0xA8)),
                "Deleted" => new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xA8, 0x4C, 0x4C)),
                "Renamed" => new SolidColorBrush(System.Windows.Media.Color.FromRgb(0xA8, 0x8A, 0x4C)),
                _ => new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x66, 0x66, 0x66))
            };
        }
        return System.Windows.Media.Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}
