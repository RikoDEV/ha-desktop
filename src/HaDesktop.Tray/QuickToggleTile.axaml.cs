using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using HaDesktop.Core.Ha;
using HaDesktop.Core.Storage;
using HaDesktop.Tray.Localization;

namespace HaDesktop.Tray;

/// <summary>
/// One Android-quick-settings-style tile: icon + label + on/off state.
/// Left-click toggles the entity; right-click opens a detail popup for the domains that have one
/// (brightness/color for a light, target humidity and mode for a humidifier).
/// </summary>
public partial class QuickToggleTile : UserControl, IEntityTile
{
    private TileConfig? _config;
    private HaEntityState? _state;

    // A standing user choice for this tile, unlike a light's own color, which is derived from the
    // entity's current state on every update.
    private Color? _customColor;

    private static readonly string[] CheckedFillKeys = { "ToggleButtonBackgroundChecked", "ToggleButtonBackgroundCheckedPointerOver", "ToggleButtonBackgroundCheckedPressed" };
    private static readonly string[] UncheckedFillKeys = { "ToggleButtonBackground", "ToggleButtonBackgroundPointerOver", "ToggleButtonBackgroundPressed" };

    public QuickToggleTile()
    {
        InitializeComponent();
        Toggle.ContextRequested += OnToggleContextRequested; // right-click, or the keyboard menu key
    }

    public void Configure(TileConfig config, double cornerRadius)
    {
        _config = config;
        _customColor = config.CustomColor is { } hex && Color.TryParse(hex, out var color) ? color : null;
        Toggle.CornerRadius = new Avalonia.CornerRadius(cornerRadius);
        this.SetTileSize(config.Size);
    }

    public void Update(HaEntityState state)
    {
        _state = state;

        IconIcon.Data = TileIcons.GeometryFor(_config?.CustomIcon ?? HaEntityDisplay.IconFor(state));
        LabelText.Text = _config?.CustomLabel ?? HaEntityDisplay.LabelFor(state);
        StateText.Text = StateFor(state);
        Toggle.IsChecked = state.IsOn;
        Toggle.SetTileName($"{LabelText.Text}: {StateText.Text}");

        // A light's current rgb_color tints the tile to match while it's on, instead of the generic
        // accent color. A custom color is a deliberate override: it wins, and shows even when off.
        ApplyColor(_customColor ?? HaEntityDisplay.LightColorFor(state), alwaysOn: _customColor is not null);
    }

    private static string StateFor(HaEntityState state) => state.State switch
    {
        "on" => Loc.Instance.Tr("Common.On"),
        "off" => Loc.Instance.Tr("Common.Off"),
        "unavailable" => Loc.Instance.Tr("BinarySensor.Unavailable"),
        var other => HaEntityDisplay.Prettify(other),
    };

    private void ApplyColor(Color? color, bool alwaysOn)
    {
        Toggle.Classes.Set("tinted", color is not null && alwaysOn);

        if (color is { } c)
        {
            var brush = new SolidColorBrush(c);
            Toggle.SetFill(brush, CheckedFillKeys);
            // A custom color (unlike a light's live tint) is meant to show even when off.
            Toggle.SetFill(alwaysOn ? brush : null, UncheckedFillKeys);

            var foreground = IsColorDark(c) ? Brushes.White : Brushes.Black;
            IconIcon.Foreground = foreground;
            LabelText.Foreground = foreground;
            StateText.Foreground = foreground;
        }
        else
        {
            Toggle.SetFill(null, CheckedFillKeys);
            Toggle.SetFill(null, UncheckedFillKeys);

            // Reverts to the theme's normal foreground instead of local-valuing it to a null brush.
            IconIcon.ClearValue(PathIcon.ForegroundProperty);
            LabelText.ClearValue(TextBlock.ForegroundProperty);
            StateText.ClearValue(TextBlock.ForegroundProperty);
        }
    }

    private static bool IsColorDark(Color color)
    {
        var luminance = (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255.0;
        return luminance < 0.55;
    }

    private void OnClick(object? sender, RoutedEventArgs e)
    {
        if (_state is not null) _ = HaActions.ToggleAsync(_state);
    }

    private void OnToggleContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        e.Handled = true;

        if (_state?.Domain == "light") LightDetailFlyout.Show(this, _state);
        else if (_state?.Domain == "humidifier") HumidifierDetailFlyout.Show(this, _state);
    }
}
