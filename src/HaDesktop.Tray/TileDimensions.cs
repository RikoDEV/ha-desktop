using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using HaDesktop.Core.Storage;

namespace HaDesktop.Tray;

/// <summary>Tile sizing shared by every tile control. A tile's width comes from the flyout's columns; its height is fixed, 160 matching GroupTile's 2-row span (2*76+8).</summary>
public static class TileDimensions
{
    public static double HeightFor(TileSize size) => TileLayoutCompactor.RowSpanFor(size) == 2 ? 160 : 76;

    public static void SetTileSize(this Control tile, TileSize size) => tile.Height = HeightFor(size);

    /// <summary>A TileConfig.CustomColor hex string (e.g. "#3498DB") as a brush, or null if unset/malformed — the tile just keeps its theme default in that case.</summary>
    public static IBrush? CustomBrushFor(TileConfig config) =>
        config.CustomColor is { } hex && Color.TryParse(hex, out var color) ? new SolidColorBrush(color) : null;

    public static readonly string[] ButtonFillKeys = { "ButtonBackground", "ButtonBackgroundPointerOver", "ButtonBackgroundPressed" };

    /// <summary>
    /// Paints a button-like control one color in every pointer state. Setting Background on it isn't
    /// enough: the theme's templates take their hover, pressed and checked fills from these resource
    /// keys, which overriding in the control's own resources replaces for this control only. A null
    /// brush restores the theme's fills.
    /// </summary>
    public static void SetFill(this Control control, IBrush? brush, params string[] resourceKeys)
    {
        foreach (var key in resourceKeys)
        {
            if (brush is null) control.Resources.Remove(key);
            else control.Resources[key] = brush;
        }
    }

    /// <summary>Sets the accessible name, and the full text as a tooltip since a small tile may have to trim it.</summary>
    public static void SetTileName(this Control tile, string? name, string? tooltip)
    {
        AutomationProperties.SetName(tile, name);
        ToolTip.SetTip(tile, tooltip);
    }
}
