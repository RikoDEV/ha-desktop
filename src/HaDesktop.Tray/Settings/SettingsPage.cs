using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using HaDesktop.Tray.Localization;

namespace HaDesktop.Tray.Settings;

/// <summary>
/// A page of the Settings window. Listens for connection and language changes for as long as it is
/// on screen, so text built in code can be regenerated — XAML-bound labels refresh on their own.
/// </summary>
public class SettingsPage : UserControl
{
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        AppSettings.ConnectionChanged += HandleConnectionChanged;
        Loc.Instance.LanguageChanged += HandleLanguageChanged;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        AppSettings.ConnectionChanged -= HandleConnectionChanged;
        Loc.Instance.LanguageChanged -= HandleLanguageChanged;
    }

    private void HandleConnectionChanged() => Dispatcher.UIThread.Post(OnConnectionChanged);
    private void HandleLanguageChanged() => Dispatcher.UIThread.Post(OnLanguageChanged);

    protected virtual void OnConnectionChanged() { }
    protected virtual void OnLanguageChanged() { }
}
