using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using HaDesktop.Core.Diagnostics;
using HaDesktop.Core.Ha;
using HaDesktop.Core.Storage;
using HaDesktop.Tray.Localization;

namespace HaDesktop.Tray.Settings;

public partial class TilesPage : SettingsPage
{
    public TilesPage()
    {
        InitializeComponent();
        TileEditorHost.Content = new TileLayoutEditor();
        _ = LoadWeatherUiAsync();
        _ = LoadMediaPlayerUiAsync();
    }

    private static readonly HashSet<string> NameAttribute = new() { "friendly_name" };

    /// <summary>The entities of one domain, with just their names — for the weather/media player entity pickers.</summary>
    private static Task<List<HaEntityState>> GetEntitiesOfDomainAsync(HaClient client, string domain) =>
        client.GetStatesAsync(id => id.StartsWith(domain + ".", StringComparison.Ordinal), NameAttribute);

    private bool _suppressWeatherEvents;

    private async Task LoadWeatherUiAsync()
    {
        _suppressWeatherEvents = true;

        var prefs = AppSettings.WeatherPrefs;
        WeatherEnabledCheckBox.IsChecked = prefs.Enabled;
        WeatherBackgroundCheckBox.IsChecked = prefs.ShowConditionBackground;
        WeatherWindHumidityCheckBox.IsChecked = prefs.ShowWindAndHumidity;
        WeatherForecastCheckBox.IsChecked = prefs.ShowForecast;

        var daysBox = WeatherForecastDaysBox;
        daysBox.SelectedItem = daysBox.Items
            .OfType<ComboBoxItem>()
            .FirstOrDefault(i => (string?)i.Tag == prefs.ForecastDays.ToString())
            ?? daysBox.Items.OfType<ComboBoxItem>().ElementAt(1); // "4 days" default

        var combo = WeatherEntityBox;
        combo.Items.Clear();

        if (HaSession.Client is { } client)
        {
            try
            {
                var weatherStates = await GetEntitiesOfDomainAsync(client, "weather");
                foreach (var state in weatherStates)
                {
                    var item = new ComboBoxItem { Content = HaEntityDisplay.LabelFor(state), Tag = state.EntityId };
                    combo.Items.Add(item);
                    if (state.EntityId == prefs.EntityId)
                        combo.SelectedItem = item;
                }
            }
            catch (Exception ex) { Log.Swallowed(ex); /* leave the list empty, user can retry by reopening Settings */ }
        }

        _suppressWeatherEvents = false;
    }

    private async void OnWeatherEnabledChanged(object? sender, RoutedEventArgs e)
    {
        if (_suppressWeatherEvents) return;
        await SaveWeatherPrefsAsync();
    }

    private async void OnWeatherEntityChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_suppressWeatherEvents) return;
        await SaveWeatherPrefsAsync();
    }

    private async void OnWeatherOptionChanged(object? sender, RoutedEventArgs e)
    {
        if (_suppressWeatherEvents) return;
        await SaveWeatherPrefsAsync();
    }

    private async void OnWeatherForecastDaysChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_suppressWeatherEvents) return;
        await SaveWeatherPrefsAsync();
    }

    private async Task SaveWeatherPrefsAsync()
    {
        var enabled = WeatherEnabledCheckBox.IsChecked == true;
        var entityId = (WeatherEntityBox.SelectedItem as ComboBoxItem)?.Tag as string;
        var showWindAndHumidity = WeatherWindHumidityCheckBox.IsChecked == true;
        var showForecast = WeatherForecastCheckBox.IsChecked == true;
        var forecastDaysTag = (WeatherForecastDaysBox.SelectedItem as ComboBoxItem)?.Tag as string;
        var forecastDays = int.TryParse(forecastDaysTag, out var days) ? days : 4;
        var showConditionBackground = WeatherBackgroundCheckBox.IsChecked == true;
        await AppSettings.SetWeatherPreferencesAsync(new WeatherPreferences(enabled, entityId, showWindAndHumidity, showForecast, forecastDays, showConditionBackground));
    }

    private bool _suppressMediaPlayerEvents;

    private async Task LoadMediaPlayerUiAsync()
    {
        _suppressMediaPlayerEvents = true;

        var prefs = AppSettings.MediaPlayerPrefs;
        MediaPlayerEnabledCheckBox.IsChecked = prefs.Enabled;
        MediaPlayerBackgroundCheckBox.IsChecked = prefs.UseAlbumArtBackground;

        var combo = MediaPlayerEntityBox;
        combo.Items.Clear();

        var autoItem = new ComboBoxItem { Content = Loc.Instance.Tr("Tiles.MediaAuto"), Tag = null };
        combo.Items.Add(autoItem);
        combo.SelectedItem = autoItem;

        if (HaSession.Client is { } client)
        {
            try
            {
                var mediaPlayerStates = await GetEntitiesOfDomainAsync(client, "media_player");
                foreach (var state in mediaPlayerStates)
                {
                    var item = new ComboBoxItem { Content = HaEntityDisplay.LabelFor(state), Tag = state.EntityId };
                    combo.Items.Add(item);
                    if (state.EntityId == prefs.EntityId)
                        combo.SelectedItem = item;
                }
            }
            catch (Exception ex) { Log.Swallowed(ex); /* leave the list empty except Auto — user can retry by reopening Settings */ }
        }

        _suppressMediaPlayerEvents = false;
    }

    private async void OnMediaPlayerEnabledChanged(object? sender, RoutedEventArgs e)
    {
        if (_suppressMediaPlayerEvents) return;
        await SaveMediaPlayerPrefsAsync();
    }

    private async void OnMediaPlayerEntityChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (_suppressMediaPlayerEvents) return;
        await SaveMediaPlayerPrefsAsync();
    }

    private async void OnMediaPlayerBackgroundChanged(object? sender, RoutedEventArgs e)
    {
        if (_suppressMediaPlayerEvents) return;
        await SaveMediaPlayerPrefsAsync();
    }

    private async Task SaveMediaPlayerPrefsAsync()
    {
        var enabled = MediaPlayerEnabledCheckBox.IsChecked == true;
        var entityId = (MediaPlayerEntityBox.SelectedItem as ComboBoxItem)?.Tag as string;
        var useAlbumArtBackground = MediaPlayerBackgroundCheckBox.IsChecked == true;
        await AppSettings.SetMediaPlayerPreferencesAsync(new MediaPlayerPreferences(enabled, entityId, useAlbumArtBackground));
    }
}
