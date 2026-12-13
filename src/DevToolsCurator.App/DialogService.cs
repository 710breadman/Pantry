using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using DevToolsCurator.Core;

namespace DevToolsCurator.App;

public sealed record ProfileReviewEntry(string Id, string Name, string Status);
public sealed record ProfileReviewSection(string Title, IReadOnlyList<ProfileReviewEntry> Entries);

public interface IDialogService
{
    bool Confirm(string title, string message);
    bool ReviewList(string title, string summary, string details, string actionLabel);
    IReadOnlyList<string>? ReviewProfile(string fileName, IReadOnlyList<ProfileReviewSection> sections, IReadOnlyList<string> unavailable);
    string? ChooseProfileFile(bool save);
    void ShowInfo(ToolScanResult result);
    void OpenOfficialDownload(string url);
    WizardDialogResult? ShowWizard(WizardSelection currentSelection, IReadOnlyList<GoalProfile> profiles, IReadOnlyList<LanguageChoice> languages, InstallPlan currentPlan, IReadOnlyList<ToolScanResult> currentResults);
    void ShowError(string title, string message);
}

public sealed class DialogService : IDialogService
{
    private const string ProfileFilter = "Pantry setup profiles (*.pantry-profile.json)|*.pantry-profile.json|JSON files (*.json)|*.json";
    private readonly Window _owner;

    public DialogService(Window owner)
    {
        _owner = owner;
    }

    public bool Confirm(string title, string message)
    {
        return MessageBox.Show(_owner, message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
    }

    public string? ChooseProfileFile(bool save)
    {
        FileDialog dialog = save
            ? new SaveFileDialog { FileName = "My PC.pantry-profile.json", OverwritePrompt = true }
            : new OpenFileDialog { CheckFileExists = true };
        dialog.Filter = ProfileFilter;
        dialog.DefaultExt = ".pantry-profile.json";
        dialog.Title = save ? "Save setup profile" : "Load setup profile";
        var paths = DevKitRuntimePaths.Resolve(AppContext.BaseDirectory);
        if (paths.IsPortable)
        {
            dialog.InitialDirectory = paths.AppBaseDirectory;
        }
        return dialog.ShowDialog(_owner) == true ? dialog.FileName : null;
    }

    public bool ReviewList(string title, string summary, string details, string actionLabel)
    {
        var list = new TextBox
        {
            Text = details,
            Padding = new Thickness(14),
            IsReadOnly = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        System.Windows.Automation.AutomationProperties.SetName(list, "Review details");
        return Review(title, summary, list, actionLabel);
    }

    public IReadOnlyList<string>? ReviewProfile(string fileName, IReadOnlyList<ProfileReviewSection> sections, IReadOnlyList<string> unavailable)
    {
        var list = new StackPanel();
        var rows = new List<(string Id, CheckBox CheckBox)>();
        foreach (var section in sections)
        {
            list.Children.Add(new TextBlock
            {
                Text = $"{section.Title} ({section.Entries.Count})",
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 10, 0, 6)
            });
            foreach (var entry in section.Entries)
            {
                var checkBox = new CheckBox
                {
                    IsChecked = true,
                    Content = new TextBlock { Text = $"{entry.Name} — {entry.Status}", TextWrapping = TextWrapping.Wrap },
                    Margin = new Thickness(0, 0, 0, 5)
                };
                checkBox.SetResourceReference(Control.ForegroundProperty, "AppTextBrush");
                System.Windows.Automation.AutomationProperties.SetName(checkBox, entry.Name);
                rows.Add((entry.Id, checkBox));
                list.Children.Add(checkBox);
            }
        }

        if (unavailable.Count > 0)
        {
            list.Children.Add(new TextBlock
            {
                Text = "Unavailable in this catalog" + Environment.NewLine + string.Join(Environment.NewLine, unavailable),
                Margin = new Thickness(0, 10, 0, 0),
                TextWrapping = TextWrapping.Wrap
            });
        }

        var scroll = new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        return Review("Review setup profile",
            $"Uncheck anything you want to leave out of {fileName}. Load selection will replace the selections covered by this profile.",
            scroll, "Load selection")
            ? rows.Where(row => row.CheckBox.IsChecked == true).Select(row => row.Id).ToArray()
            : null;
    }

    private bool Review(string title, string summary, FrameworkElement body, string actionLabel)
    {
        var window = new Window
        {
            Owner = _owner,
            Title = title,
            Width = 620,
            Height = 475,
            MinWidth = 450,
            MinHeight = 330,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        window.SetResourceReference(Control.BackgroundProperty, "AppBackgroundBrush");
        window.SetResourceReference(Control.ForegroundProperty, "AppTextBrush");

        window.FontSize = 14;
        var content = new DockPanel { Margin = new Thickness(24) };
        var intro = new TextBlock { Text = summary, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12) };
        DockPanel.SetDock(intro, Dock.Top);
        content.Children.Add(intro);

        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0) };
        var cancel = new Button { Content = "Cancel", IsCancel = true, Padding = new Thickness(14, 7, 14, 7), Margin = new Thickness(0, 0, 8, 0) };
        var accept = new Button { Content = actionLabel, Padding = new Thickness(14, 7, 14, 7) };
        cancel.SetResourceReference(FrameworkElement.StyleProperty, "AmberButton");
        accept.SetResourceReference(FrameworkElement.StyleProperty, "AmberButton");
        accept.SetResourceReference(Control.BackgroundProperty, "PrimaryBrush");
        accept.Foreground = System.Windows.Media.Brushes.Black;
        accept.Click += (_, _) => window.DialogResult = true;
        actions.Children.Add(cancel);
        actions.Children.Add(accept);
        DockPanel.SetDock(actions, Dock.Bottom);
        content.Children.Add(actions);

        content.Children.Add(body);
        window.Content = content;
        return window.ShowDialog() == true;
    }

    public void OpenOfficialDownload(string url) => OpenOfficialDownload(_owner, url);

    internal static void OpenOfficialDownload(Window owner, string url)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(owner, url, "Could not open the download", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    public void ShowInfo(ToolScanResult result)
    {
        var dialog = new ToolInfoDialog(result) { Owner = _owner };
        dialog.ShowDialog();
    }

    public WizardDialogResult? ShowWizard(WizardSelection currentSelection, IReadOnlyList<GoalProfile> profiles, IReadOnlyList<LanguageChoice> languages, InstallPlan currentPlan, IReadOnlyList<ToolScanResult> currentResults)
    {
        var dialog = new WizardDialog(currentSelection, profiles, languages, currentPlan, currentResults) { Owner = _owner };
        return dialog.ShowDialog() == true ? dialog.Result : null;
    }

    public void ShowError(string title, string message)
    {
        MessageBox.Show(_owner, message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
