using System.Windows;
using DevToolsCurator.Core;

namespace DevToolsCurator.App;

public partial class ToolInfoDialog : Window
{
    private readonly string? _officialDownloadUrl;

    public ToolInfoDialog(ToolScanResult result)
    {
        InitializeComponent();
        DataContext = ToolInfoDialogViewModel.FromTool(result);
        _officialDownloadUrl = result.Tool?.FallbackUrls.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(_officialDownloadUrl))
        {
            OfficialDownloadButton.Content = (result.CanOpenWebsite || result.IsWebApp) ? "Official website" : "Official download page";
            OfficialDownloadButton.Visibility = Visibility.Visible;
        }
    }

    private void OfficialDownload_OnClick(object sender, RoutedEventArgs e)
    {
        if (_officialDownloadUrl is not null)
        {
            DialogService.OpenOfficialDownload(this, _officialDownloadUrl);
        }
    }
}
