using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using HaDesktop.Core.Ha;
using HaDesktop.Tray.Localization;

namespace HaDesktop.Tray;

/// <summary>Runs the most recently scheduled action once input has been quiet for a moment, so dragging a slider or tapping a stepper sends Home Assistant one service call instead of one per intermediate value.</summary>
internal sealed class Debouncer
{
    private readonly DispatcherTimer _timer;
    private Func<Task>? _pending;

    public Debouncer(int delayMilliseconds = 250)
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(delayMilliseconds) };
        _timer.Tick += async (_, _) =>
        {
            _timer.Stop();
            var action = _pending;
            _pending = null;
            if (action is not null) await action();
        };
    }

    public void Schedule(Func<Task> action)
    {
        _pending = action;
        _timer.Stop();
        _timer.Start();
    }
}

/// <summary>Building blocks shared by the popups that open from a tile.</summary>
internal static class DetailFlyoutControls
{
    public const double Width = 320;

    /// <summary>Opens a popup under <paramref name="anchor"/>: an icon-and-title header over the given sections.</summary>
    public static Flyout Show(Control anchor, string title, string iconKey, string? subtitle, double width, params Control[] sections)
    {
        var heading = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        heading.Children.Add(new TextBlock { Text = title, Classes = { "bodyStrong" }, TextTrimming = TextTrimming.CharacterEllipsis });
        if (subtitle is not null)
            heading.Children.Add(new TextBlock { Text = subtitle, Classes = { "caption", "secondary" }, TextWrapping = TextWrapping.Wrap });
        Grid.SetColumn(heading, 1);

        var header = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            ColumnSpacing = 12,
            Margin = new Avalonia.Thickness(4, 0, 4, 4),
            Children = { new PathIcon { Data = TileIcons.GeometryFor(iconKey), Width = 20, Height = 20, VerticalAlignment = VerticalAlignment.Center }, heading },
        };

        var content = new StackPanel { Width = width, Margin = new Avalonia.Thickness(12), Spacing = 8 };
        content.Children.Add(header);
        content.Children.AddRange(sections);

        var flyout = new Flyout { Content = content, Placement = PlacementMode.Bottom };
        flyout.FlyoutPresenterClasses.Add("detail");
        FlyoutBase.SetAttachedFlyout(anchor, flyout);
        flyout.ShowAt(anchor);
        return flyout;
    }

    /// <summary>The popup for one entity, headed by the name and icon its tile shows.</summary>
    public static Flyout Show(Control anchor, HaEntityState state, string? subtitle, params Control[] sections)
    {
        var tile = AppSettings.SelectedTiles.FirstOrDefault(t => t.EntityId == state.EntityId);
        return Show(anchor, tile?.CustomLabel ?? HaEntityDisplay.LabelFor(state), tile?.CustomIcon ?? HaEntityDisplay.IconFor(state), subtitle, Width, sections);
    }

    public static Border Card(params Control[] children)
    {
        var panel = new StackPanel { Spacing = 8 };
        panel.Children.AddRange(children);
        return new Border { Classes = { "card", "compact" }, Child = panel };
    }

    /// <summary>
    /// A card with a label and -/value/+ controls. Changes are debounced before <paramref name="onChanged"/>
    /// runs. With <paramref name="snapToStep"/>, each press also rounds the value onto the step grid
    /// (a thermostat set to 21.3 with a 0.5 step goes to 21.5, not 21.8).
    /// </summary>
    public static Control BuildStepper(string label, double initial, double min, double max, double step, bool snapToStep, Func<double, string> format, Func<double, Task> onChanged)
    {
        var value = initial;
        var valueText = new TextBlock { Text = format(value), Classes = { "bodyStrong" }, Width = 56, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var debouncer = new Debouncer();

        void Step(double delta)
        {
            var next = snapToStep ? Math.Round((value + delta) / step) * step : value + delta;
            value = Math.Clamp(next, min, max);
            valueText.Text = format(value);
            debouncer.Schedule(() => onChanged(value));
        }

        var minusButton = BuildStepButton("minus", Loc.Instance.Tr("A11y.Decrease", label));
        minusButton.Click += (_, _) => Step(-step);

        var plusButton = BuildStepButton("plus", Loc.Instance.Tr("A11y.Increase", label));
        plusButton.Click += (_, _) => Step(step);

        var controls = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
        controls.Children.Add(minusButton);
        controls.Children.Add(valueText);
        controls.Children.Add(plusButton);
        Grid.SetColumn(controls, 1);

        return Card(new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("*,Auto"),
            ColumnSpacing = 12,
            Children =
            {
                new TextBlock { Text = label, Classes = { "body" }, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center },
                controls,
            },
        });
    }

    private static Button BuildStepButton(string iconKey, string accessibleName)
    {
        var button = new Button
        {
            Content = new PathIcon { Data = TileIcons.GeometryFor(iconKey), Width = 14, Height = 14 },
            Width = 32,
            Height = 32,
            Padding = new Avalonia.Thickness(0),
        };
        AutomationProperties.SetName(button, accessibleName);
        return button;
    }

    /// <summary>A row of toggle-style buttons, one per mode, with the current one pre-highlighted and re-highlighted immediately on click (the flyout has no live state feed of its own).</summary>
    public static Control BuildModeRow(string[] modes, string? currentMode, Func<string, string> displayNameFor, Func<string, Task> onSelect)
    {
        var panel = new WrapPanel { Margin = new Avalonia.Thickness(0, 0, -4, -4) }; // cancels the last buttons' spacing
        var buttons = new List<Button>();

        foreach (var mode in modes)
        {
            var button = new Button { Content = displayNameFor(mode), Margin = new Avalonia.Thickness(0, 0, 4, 4), MinWidth = 64, HorizontalContentAlignment = HorizontalAlignment.Center };
            if (mode == currentMode) button.Classes.Add("accent");

            button.Click += async (_, _) =>
            {
                foreach (var other in buttons) other.Classes.Remove("accent");
                button.Classes.Add("accent");
                await onSelect(mode);
            };

            buttons.Add(button);
            panel.Children.Add(button);
        }

        return panel;
    }

    public static TextBlock BuildSectionLabel(string text) => new() { Text = text, Classes = { "caption", "secondary" } };
}
