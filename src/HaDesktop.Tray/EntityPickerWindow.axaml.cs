using Avalonia.Automation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using FluentAvalonia.UI.Windowing;
using HaDesktop.Core.Ha;
using HaDesktop.Core.Storage;
using HaDesktop.Tray.Localization;

namespace HaDesktop.Tray;

/// <summary>
/// Searchable, type-filterable checklist of light/switch/cover/sensor
/// entities, used to pick which ones show up as flyout tiles instead of the
/// previous "first 8" default.
/// </summary>
public partial class EntityPickerWindow : FAAppWindow
{
    private static readonly HashSet<string> PickableDomains = new()
    {
        "light", "switch", "cover", "sensor", "binary_sensor", "camera", "climate", "fan", "humidifier", "lawn_mower",
    };

    // All a row shows is a name and an icon — no need to hold every attribute of every entity in HA.
    private static readonly HashSet<string> RowAttributes = new() { "friendly_name", "device_class" };

    private readonly List<(string EntityId, string Domain, string Label, CheckBox CheckBox, Control Row)> _rows = new();

    public EntityPickerWindow()
    {
        InitializeComponent();
        WindowMaterial.Apply(this, AcrylicSurface, SolidSurface);
        // As in Settings: only Windows lets the app draw into the title bar.
        if (OperatingSystem.IsWindows())
        {
            TitleBar.ExtendsContentIntoTitleBar = true;
            TitleBar.Height = 48;
        }
        else
        {
            TitlePanel.IsVisible = false;
        }

        // Set after InitializeComponent, not via XAML SelectedIndex="0" — that fires
        // SelectionChanged during EndInit, before the window's name scope is fully
        // populated, so FindControl calls inside the handler throw.
        DomainFilterBox.SelectedIndex = 0;
        _ = LoadAsync();
    }

    private async Task LoadAsync()
    {
        var status = StatusText;
        var panel = RowsPanel;
        var client = HaSession.Client;

        if (client is null)
        {
            status.Text = Loc.Instance.Tr("Picker.NotConnected");
            return;
        }

        List<HaEntityState> states;
        try
        {
            states = await GetPickableStatesAsync(client);
        }
        catch (Exception ex)
        {
            status.Text = Loc.Instance.Tr("Picker.LoadError", ex.Message);
            return;
        }

        var selected = TileSelection.SelectedEntityIds(AppSettings.SelectedTiles);

        foreach (var state in states)
        {
            var label = HaEntityDisplay.LabelFor(state);
            var checkBox = new CheckBox
            {
                Content = EntityRow.Build(HaEntityDisplay.IconFor(state), label, state.EntityId),
                IsChecked = selected.Contains(state.EntityId),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                MinHeight = 52,
                Classes = { "twoLine" },
            };
            AutomationProperties.SetName(checkBox, $"{label}, {state.EntityId}");
            var row = new Border { Classes = { "card", "row" }, Child = checkBox };
            _rows.Add((state.EntityId, state.Domain, label, checkBox, row));
            panel.Children.Add(row);
        }

        status.Text = Loc.Instance.Tr("Picker.EntityCount", _rows.Count);
    }

    /// <summary>Every entity that can be shown as a tile, ordered by name.</summary>
    internal static async Task<List<HaEntityState>> GetPickableStatesAsync(HaClient client) =>
        (await client.GetStatesAsync(IsPickable, RowAttributes)).OrderBy(HaEntityDisplay.LabelFor, StringComparer.OrdinalIgnoreCase).ToList();

    private static bool IsPickable(string entityId)
    {
        var dot = entityId.IndexOf('.');
        return dot > 0 && PickableDomains.Contains(entityId[..dot]);
    }

    private void OnSearchChanged(object? sender, TextChangedEventArgs e) => ApplyFilter();

    private void OnDomainFilterChanged(object? sender, SelectionChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        var query = SearchBox.Text?.Trim() ?? string.Empty;
        var domainFilter = (DomainFilterBox.SelectedItem as ComboBoxItem)?.Tag as string ?? "";

        foreach (var (entityId, domain, label, _, row) in _rows)
        {
            var matchesDomain = domainFilter.Length == 0 || domain == domainFilter;
            var matchesSearch = query.Length == 0
                || label.Contains(query, StringComparison.OrdinalIgnoreCase)
                || entityId.Contains(query, StringComparison.OrdinalIgnoreCase);

            row.IsVisible = matchesDomain && matchesSearch;
        }
    }

    private void OnCancelClicked(object? sender, RoutedEventArgs e) => Close();

    private async void OnSaveClicked(object? sender, RoutedEventArgs e)
    {
        // Existing tiles keep their rename/icon overrides, and group tiles keep their still-ticked members.
        var chosenIds = _rows.Where(r => r.CheckBox.IsChecked == true).Select(r => r.EntityId).ToList();
        var chosen = TileSelection.Apply(AppSettings.SelectedTiles, chosenIds);

        await AppSettings.SetSelectedTilesAsync(chosen);
        Close();
    }
}
