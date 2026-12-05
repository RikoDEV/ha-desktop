using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using HaDesktop.Tray.Localization;

namespace HaDesktop.Tray.Settings;

public partial class NotificationsPage : SettingsPage
{
    public NotificationsPage()
    {
        InitializeComponent();
        LoadNotificationsUi();
    }

    protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        PropertyChanged += (_, change) =>
        {
            // The device name may have been edited on the Sensors page since this one was built.
            if (change.Property == IsVisibleProperty && IsVisible) LoadNotificationsUi();
        };
    }

    protected override void OnLanguageChanged() => LoadNotificationsUi();

    private async void OnNotificationsChanged(object? sender, RoutedEventArgs e)
    {
        var isChecked = NotificationsCheckBox.IsChecked == true;
        await AppSettings.SetNotificationsEnabledAsync(isChecked);
    }

    private void LoadNotificationsUi()
    {
        NotificationsCheckBox.IsChecked = AppSettings.NotificationsEnabled;

        var slug = ApproximateHaSlug(AppSettings.SensorPrefs.DeviceName);
        NotifyServiceItem.Content = new TextBlock { Text = Loc.Instance.Tr("Notifications.ServiceText", slug), Classes = { "caption", "secondary" }, TextWrapping = Avalonia.Media.TextWrapping.Wrap };
    }

    private static string ApproximateHaSlug(string name)
    {
        var lowered = name.Trim().ToLowerInvariant();
        var sb = new System.Text.StringBuilder();
        var lastWasUnderscore = false;
        foreach (var ch in lowered)
        {
            if (char.IsLetterOrDigit(ch)) { sb.Append(ch); lastWasUnderscore = false; }
            else if (!lastWasUnderscore && sb.Length > 0) { sb.Append('_'); lastWasUnderscore = true; }
        }
        return sb.ToString().TrimEnd('_');
    }

    private async void OnTestNotificationClicked(object? sender, RoutedEventArgs e)
    {
        await NotificationRelay.SendTestNotificationAsync();
    }
}
