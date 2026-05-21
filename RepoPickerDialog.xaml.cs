using System.IO;
using System.Windows;
using System.Windows.Interop;
using PromptAnalyzer.Services;

namespace PromptAnalyzer;

public class Win32Window(System.Windows.Window owner) : System.Windows.Forms.IWin32Window
{
    public IntPtr Handle { get; } = new WindowInteropHelper(owner).Handle;
}

public partial class RepoPickerDialog : Window
{
    public string? SelectedPath { get; private set; }

    readonly I18N _i18n;

    public RepoPickerDialog(I18N i18n, string currentPath = "")
    {
        InitializeComponent();
        _i18n = i18n;
        PathBox.Text = currentPath;
        ApplyLanguage();
    }

    void ApplyLanguage()
    {
        var t = _i18n;
        DialogTitle.Text = t["RepoPicker.Title"];
        DialogDesc.Text = t["RepoPicker.Desc"];
        BrowseLabel.Text = t["RepoPicker.Browse"];
        OkLabel.Text = t["RepoPicker.Ok"];
        CancelLabel.Text = t["RepoPicker.Cancel"];
    }

    void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = _i18n["RepoPicker.BrowseDesc"],
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false
        };

        if (!string.IsNullOrEmpty(PathBox.Text) && Directory.Exists(PathBox.Text))
            dialog.InitialDirectory = PathBox.Text;

        if (dialog.ShowDialog(new Win32Window(this)) == System.Windows.Forms.DialogResult.OK)
        {
            PathBox.Text = dialog.SelectedPath;
            ValidationError.Visibility = Visibility.Collapsed;
        }
    }

    void OkButton_Click(object sender, RoutedEventArgs e)
    {
        var path = PathBox.Text.Trim();
        if (string.IsNullOrEmpty(path))
        {
            ShowError(_i18n["RepoPicker.EmptyPath"]);
            return;
        }

        if (!Directory.Exists(path))
        {
            ShowError(_i18n["RepoPicker.NotDir"]);
            return;
        }

        if (!Directory.Exists(Path.Combine(path, ".git")))
        {
            ShowError(_i18n["RepoPicker.NotGit"]);
            return;
        }

        if (!Directory.Exists(Path.Combine(path, "packages", "opencode")))
        {
            ShowError(_i18n["RepoPicker.NoOpencode"]);
            return;
        }

        SelectedPath = path;
        DialogResult = true;
    }

    void ShowError(string msg)
    {
        ValidationError.Text = msg;
        ValidationError.Visibility = Visibility.Visible;
    }

    void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
    }
}
