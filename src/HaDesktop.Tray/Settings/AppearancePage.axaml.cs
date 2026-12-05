using Avalonia.Controls;
using Avalonia.Interactivity;
using HaDesktop.Core.Storage;

namespace HaDesktop.Tray.Settings;

public partial class AppearancePage : SettingsPage
{
    public AppearancePage()
    {
        InitializeComponent();
        LoadAppearanceUi();
    }

    private void LoadAppearanceUi()
    {
        TransparencyToggle.IsChecked = PreferenceStores.Transparency.IsEnabled;
        TileShapeBox.SelectedIndex = (int)AppSettings.Appearance.Shape; // the items are listed in enum order
    }

    private async void OnTransparencyChanged(object? sender, RoutedEventArgs e) =>
        await PreferenceStores.Transparency.SaveAsync(TransparencyToggle.IsChecked ?? true);

    private async void OnTileShapeChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (TileShapeBox.SelectedIndex < 0) return;
        var shape = (TileShape)TileShapeBox.SelectedIndex;
        if (shape == AppSettings.Appearance.Shape) return; // loading the page, not a choice

        await AppSettings.SetAppearanceAsync(new AppearancePreferences(shape));
    }
}
