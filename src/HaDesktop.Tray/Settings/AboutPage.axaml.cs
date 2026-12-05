using System.Threading.Tasks;
using Avalonia.Interactivity;
using FluentAvalonia.UI.Controls;
using HaDesktop.Core.Updates;
using HaDesktop.Tray.Localization;

namespace HaDesktop.Tray.Settings;

public partial class AboutPage : SettingsPage
{
    public AboutPage()
    {
        InitializeComponent();
        AppIcon.Data = TileIcons.GeometryFor("cover");
        LoadAboutUi();
        _ = CheckForAppUpdateAsync();
    }

    protected override void OnLanguageChanged() => LoadAboutUi();

    private void LoadAboutUi()
    {
        var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
        VersionCard.Header = version is null ? Loc.Instance.Tr("About.DevelopmentBuild") : $"{Loc.Instance.Tr("About.Version")} {version.ToString(3)}";

        UpdateCheckToggle.IsChecked = AppSettings.UpdateCheckEnabled;
        RenderUpdateStatus();
    }

    private void OnAuthorLinkClicked(object? sender, RoutedEventArgs e)
    {
        ShellLauncher.TryOpen("https://riko.dev");
    }

    private void OnGitHubLinkClicked(object? sender, RoutedEventArgs e)
    {
        ShellLauncher.TryOpen("https://github.com/RikoDEV/ha-desktop");
    }

    private void OnReportIssueClicked(object? sender, RoutedEventArgs e)
    {
        ShellLauncher.TryOpen("https://github.com/RikoDEV/ha-desktop/issues");
    }

    private void OnViewReleaseClicked(object? sender, RoutedEventArgs e)
    {
        if (_latestReleaseUrl is null) return;
        ShellLauncher.TryOpen(_latestReleaseUrl);
    }

    private async void OnUpdateCheckToggled(object? sender, RoutedEventArgs e)
    {
        var isChecked = UpdateCheckToggle.IsChecked == true;
        await AppSettings.SetUpdateCheckEnabledAsync(isChecked);

        if (isChecked)
        {
            _ = CheckForAppUpdateAsync();
        }
        else
        {
            _appUpdateStatus = null;
            _latestVersionLabel = null;
            _latestReleaseUrl = null;
            RenderUpdateStatus();
        }
    }

    private async void OnCheckForUpdatesClicked(object? sender, RoutedEventArgs e) => await CheckForAppUpdateAsync();

    private AppUpdateCheckStatus? _appUpdateStatus;
    private string? _latestVersionLabel;
    private string? _latestReleaseUrl;
    private int _appUpdateCheckToken;

    /// <summary>
    /// Runs on Settings open and on "Check Now" — respects the toggle (a manual click still checks
    /// even while auto-check is off, same as HA's own Updates card lets you refresh regardless of
    /// any polling setting). Never surfaces network errors as a false "you're up to date"; see
    /// <see cref="GitHubUpdateChecker"/>.
    /// </summary>
    private async Task CheckForAppUpdateAsync()
    {
        if (!AppSettings.UpdateCheckEnabled)
        {
            RenderUpdateStatus();
            return;
        }

        var myToken = ++_appUpdateCheckToken;
        _appUpdateStatus = null;
        RenderUpdateStatus();
        CheckForUpdatesButton.IsEnabled = false;

        var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
        var result = version is null
            ? AppUpdateCheckResult.Failed
            : await GitHubUpdateChecker.CheckAsync(version);

        if (myToken != _appUpdateCheckToken) return; // superseded by a later check while we were awaiting

        CheckForUpdatesButton.IsEnabled = true;
        _appUpdateStatus = result.Status;
        _latestVersionLabel = result.LatestVersion;
        _latestReleaseUrl = result.ReleaseUrl;
        RenderUpdateStatus();
    }

    /// <summary>Re-renders from the last known result — called after a real check and again on language
    /// switch, so switching languages doesn't re-hit GitHub's API just to relocalize the same status.</summary>
    private void RenderUpdateStatus()
    {
        var (message, icon, severity) = !AppSettings.UpdateCheckEnabled
            ? (Loc.Instance.Tr("Update.Disabled"), "info", "secondary")
            : _appUpdateStatus switch
            {
                null => (Loc.Instance.Tr("Update.Checking"), "info", "secondary"),
                AppUpdateCheckStatus.UpdateAvailable => (Loc.Instance.Tr("Update.Available", _latestVersionLabel), "warning", "caution"),
                AppUpdateCheckStatus.Failed => (Loc.Instance.Tr("Update.Failed"), "warning", "critical"),
                _ => (Loc.Instance.Tr("Update.UpToDate"), "info", "success"),
            };

        UpdateStatusText.Text = message;
        UpdateStatusIcon.Data = TileIcons.GeometryFor(icon);
        foreach (var name in new[] { "secondary", "caution", "critical", "success" })
            UpdateStatusIcon.Classes.Set(name, name == severity);
        ViewReleaseButton.IsVisible = AppSettings.UpdateCheckEnabled && _appUpdateStatus == AppUpdateCheckStatus.UpdateAvailable;
    }
}
