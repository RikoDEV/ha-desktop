using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using FluentAvalonia.UI.Controls;
using HaDesktop.Core.Diagnostics;
using HaDesktop.Core.Storage;
using HaDesktop.Tray.Localization;

namespace HaDesktop.Tray;

/// <summary>Dialog for changing a tile's entity, name, icon and color, opened from the tile list in Settings.</summary>
public static class TileEditDialog
{
    // Fixed palette rather than a full color picker (à la LightDetailFlyout's ColorSpectrum) —
    // this colors the whole card's background, not a light's actual bulb color, so a handful of
    // tasteful, readable-with-white-or-black-text swatches covers it without the extra weight of
    // a spectrum wheel for what's a cosmetic-only pick.
    private static readonly (string NameKey, byte R, byte G, byte B)[] ColorSwatches =
    {
        ("Light.ColorRed", 244, 67, 54), ("Light.ColorOrange", 255, 152, 0), ("Light.ColorYellow", 255, 214, 0), ("Light.ColorGreen", 76, 175, 80),
        ("Color.Cyan", 0, 188, 212), ("Light.ColorBlue", 41, 121, 255), ("Light.ColorPurple", 156, 39, 176), ("Color.Gray", 120, 144, 156),
    };

    public static async Task ShowAsync(Control anchor, string entityId, string? currentLabel, string? currentIconKey, string defaultLabel, string defaultIconKey, bool currentIsGauge, string? currentColor, Func<string, string?, string?, bool, string?, Task> onSave)
    {
        var selectedEntityId = entityId;
        var labelBox = new TextBox { PlaceholderText = defaultLabel, Text = currentLabel };
        AutomationProperties.SetName(labelBox, Loc.Instance.Tr("TileEdit.CustomName"));
        var gaugeCheckBox = new CheckBox { Content = Loc.Instance.Tr("TileEdit.DisplayAsGauge"), IsChecked = currentIsGauge, IsVisible = IsSensor(entityId) };

        var entityBox = BuildEntityBox(entityId, choice =>
        {
            selectedEntityId = choice?.EntityId ?? entityId;
            labelBox.PlaceholderText = choice?.Label ?? defaultLabel;
            gaugeCheckBox.IsVisible = IsSensor(selectedEntityId);
        });

        string? selectedColor = currentColor;
        Button? selectedColorButton = null;
        var colorRow = new WrapPanel { Margin = new Avalonia.Thickness(-2, 0) };
        foreach (var (nameKey, r, g, b) in ColorSwatches)
        {
            var hex = $"#{r:X2}{g:X2}{b:X2}";
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            var swatch = new Button { Classes = { "swatch" }, Background = brush };
            swatch.SetFill(brush, TileDimensions.ButtonFillKeys);
            ToolTip.SetTip(swatch, Loc.Instance.Tr(nameKey));
            AutomationProperties.SetName(swatch, Loc.Instance.Tr(nameKey));
            if (hex == selectedColor)
            {
                swatch.Classes.Add("selected");
                selectedColorButton = swatch;
            }

            swatch.Click += (_, _) =>
            {
                var wasSelected = selectedColorButton == swatch;
                selectedColorButton?.Classes.Remove("selected");

                // Clicking the already-selected swatch deselects it — back to the tile's default color.
                selectedColorButton = wasSelected ? null : swatch;
                selectedColor = wasSelected ? null : hex;
                selectedColorButton?.Classes.Add("selected");
            };

            colorRow.Children.Add(swatch);
        }

        string? selectedIconKey = currentIconKey;
        Button? selectedButton = null;
        var iconButtons = new List<(string Key, Button Button)>();

        var iconRow = new WrapPanel();
        foreach (var key in TileIcons.Paths.Keys.Where(TileIcons.IsPickable))
        {
            var iconButton = new Button
            {
                Content = new PathIcon { Data = TileIcons.GeometryFor(key), Width = 18, Height = 18 },
                Width = 39,
                Height = 39,
                Margin = new Avalonia.Thickness(2),
                Padding = new Avalonia.Thickness(0),
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
            };
            AutomationProperties.SetName(iconButton, HaEntityDisplay.Prettify(key.Replace('-', '_')));
            SetChosen(iconButton, key == selectedIconKey);
            if (key == selectedIconKey)
            {
                selectedButton = iconButton;
                iconButton.AttachedToVisualTree += (_, _) => Dispatcher.UIThread.Post(() => iconButton.BringIntoView(), DispatcherPriority.Loaded);
            }

            iconButton.Click += (_, _) =>
            {
                if (selectedButton is not null) SetChosen(selectedButton, false);
                SetChosen(iconButton, true);
                selectedButton = iconButton;
                selectedIconKey = key;
            };

            iconRow.Children.Add(iconButton);
        }

        var iconGrid = new Border
        {
            Classes = { "card" },
            Padding = new Avalonia.Thickness(4),
            Child = new ScrollViewer { Content = iconRow, MaxHeight = 172 },
        };

        var content = new StackPanel { Spacing = 16, Width = 440 };
        content.Children.Add(Field("TileEdit.Entity", entityBox));
        content.Children.Add(Field("TileEdit.CustomName", labelBox));
        content.Children.Add(Field("TileEdit.Icon", iconGrid));
        content.Children.Add(Field("TileEdit.Color", colorRow));
        content.Children.Add(gaugeCheckBox);

        if (TopLevel.GetTopLevel(anchor) is not { } owner) return;

        var dialog = new FAContentDialog
        {
            Title = Loc.Instance.Tr("Tiles.RenameTooltip"),
            Content = content,
            PrimaryButtonText = Loc.Instance.Tr("TileEdit.Save"),
            SecondaryButtonText = Loc.Instance.Tr("TileEdit.ResetToDefault"),
            CloseButtonText = Loc.Instance.Tr("Connection.Cancel"),
            DefaultButton = FAContentDialogButton.Primary,
        };

        switch (await dialog.ShowAsync(owner))
        {
            case FAContentDialogResult.Primary:
                var label = string.IsNullOrWhiteSpace(labelBox.Text) ? null : labelBox.Text.Trim();
                await onSave(selectedEntityId, label, selectedIconKey, gaugeCheckBox.IsVisible && gaugeCheckBox.IsChecked == true, selectedColor);
                break;
            case FAContentDialogResult.Secondary:
                // Resets the looks only; which entity the tile shows isn't one of them.
                await onSave(entityId, null, null, false, null);
                break;
        }
    }

    private static Control Field(string labelKey, Control control) => new StackPanel
    {
        Spacing = 4,
        Children = { new TextBlock { Text = Loc.Instance.Tr(labelKey), Classes = { "body" } }, control },
    };

    /// <summary>The chosen icon is filled with the accent color; the others have no chrome until hovered.</summary>
    private static void SetChosen(Button button, bool chosen)
    {
        button.Classes.Set("accent", chosen);
        button.Classes.Set("subtle", !chosen);
    }

    private sealed record EntityChoice(string EntityId, string Label, string IconKey)
    {
        // What the box shows once picked, and what typing is matched against.
        public override string ToString() => $"{Label} ({EntityId})";
    }

    private static bool IsSensor(string entityId) => entityId.StartsWith("sensor.", StringComparison.Ordinal);

    /// <summary>
    /// A searchable list of the entities no other tile shows yet. Left empty it means "keep the
    /// current one", whose id it shows as the placeholder.
    /// </summary>
    private static AutoCompleteBox BuildEntityBox(string entityId, Action<EntityChoice?> onChosen)
    {
        var box = new AutoCompleteBox
        {
            PlaceholderText = entityId,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            MinimumPrefixLength = 0,
            MaxDropDownHeight = 240,
            FilterMode = AutoCompleteFilterMode.Contains,
            // The same row cards as in the Choose Tiles window.
            Classes = { "entities" },
            ItemTemplate = new FuncDataTemplate<EntityChoice>((choice, _) => choice is null ? null : new Border
            {
                Classes = { "card", "row" },
                MinHeight = 52,
                Child = EntityRow.Build(choice.IconKey, choice.Label, choice.EntityId),
            }),
        };
        AutomationProperties.SetName(box, Loc.Instance.Tr("TileEdit.Entity"));
        ToolTip.SetTip(box, Loc.Instance.Tr("TileEdit.EntityHint"));
        box.SelectionChanged += (_, _) => onChosen(box.SelectedItem as EntityChoice);
        // A click on the empty box browses the whole list. Not on focus: the popup focuses the box as
        // it opens, which would drop the list over everything else before it was asked for.
        box.AddHandler(InputElement.PointerReleasedEvent, (_, _) => ShowAll(box), RoutingStrategies.Bubble, handledEventsToo: true);
        box.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Down && !box.IsDropDownOpen) ShowAll(box);
        };
        _ = LoadChoicesAsync(box, entityId);
        return box;
    }

    private static void ShowAll(AutoCompleteBox box)
    {
        if (!string.IsNullOrEmpty(box.Text) || box.IsDropDownOpen) return;

        box.PopulateComplete(); // nothing has been typed yet, so the list has never been filled
        box.IsDropDownOpen = true;
    }

    private static async Task LoadChoicesAsync(AutoCompleteBox box, string entityId)
    {
        if (HaSession.Client is not { } client)
        {
            box.IsEnabled = false;
            return;
        }

        try
        {
            var taken = TileSelection.SelectedEntityIds(AppSettings.SelectedTiles);
            box.ItemsSource = (await EntityPickerWindow.GetPickableStatesAsync(client))
                .Where(s => !taken.Contains(s.EntityId))
                .Select(s => new EntityChoice(s.EntityId, HaEntityDisplay.LabelFor(s), HaEntityDisplay.IconFor(s)))
                .ToList();
        }
        catch (Exception ex)
        {
            Log.Swallowed(ex); // the rest of the popup still works without the list
            box.IsEnabled = false;
        }
    }
}
