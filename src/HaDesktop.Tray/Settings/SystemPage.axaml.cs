using HaDesktop.Core.Storage;
using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using HaDesktop.Core.Autostart;
using HaDesktop.Core.Diagnostics;
using HaDesktop.Tray.Localization;

namespace HaDesktop.Tray.Settings;

public partial class SystemPage : SettingsPage
{
    public SystemPage()
    {
        InitializeComponent();
        LoadLanguageUi();
        _ = LoadAutostartStateAsync();
    }

    private async Task LoadAutostartStateAsync() => AutostartCheckBox.IsChecked = await AutostartManager.Current.IsEnabledAsync();

    private async void OnAutostartChanged(object? sender, RoutedEventArgs e)
    {
        var isChecked = AutostartCheckBox.IsChecked == true;
        AutostartError.IsOpen = false;

        try
        {
            await AutostartManager.Current.SetEnabledAsync(isChecked);
        }
        catch (Exception ex)
        {
            Log.Swallowed(ex);
            AutostartError.Message = Loc.Instance.Tr("Connection.StartupError", ex.Message);
            AutostartError.IsOpen = true;
            AutostartCheckBox.IsChecked = !isChecked; // revert the toggle since it didn't actually take effect
        }
    }

    private bool _suppressLanguageEvents;

    private void LoadLanguageUi()
    {
        _suppressLanguageEvents = true;
        var box = LanguageBox;
        box.SelectedItem = box.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (string?)i.Tag == AppSettings.Language.ToString())
            ?? box.Items.OfType<ComboBoxItem>().First();
        _suppressLanguageEvents = false;
    }

    private async void OnLanguageSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (_suppressLanguageEvents) return;
        var tag = (LanguageBox.SelectedItem as ComboBoxItem)?.Tag as string;
        if (tag is null || !Enum.TryParse<AppLanguage>(tag, out var language)) return;

        await AppSettings.SetLanguageAsync(language);
    }
}
