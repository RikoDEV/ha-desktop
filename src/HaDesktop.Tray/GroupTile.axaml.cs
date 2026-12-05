using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using HaDesktop.Core.Ha;
using HaDesktop.Core.Storage;

namespace HaDesktop.Tray;

/// <summary>
/// One 2x2 grid slot showing up to 4 entities as mini icon+state quadrants — tapping a quadrant
/// performs that entity's quick action (toggle for light/switch, open/close cycle for cover).
/// Analogous to a Windows Start Menu folder tile. Always 184x160; its TileConfig's size is ignored.
/// </summary>
public partial class GroupTile : UserControl, IEntityTile
{
    private readonly ToggleButton[] _quadrants = new ToggleButton[4];
    private readonly HaEntityState?[] _members = new HaEntityState?[4];
    private IReadOnlyList<string> _memberIds = Array.Empty<string>();

    public GroupTile()
    {
        InitializeComponent();

        for (var i = 0; i < _quadrants.Length; i++)
        {
            var index = i;
            var quadrant = new ToggleButton
            {
                Classes = { "tileButton" },
                Padding = new Thickness(2),
                Cursor = new Cursor(StandardCursorType.Hand),
                IsVisible = false,
            };
            quadrant.Click += (_, _) =>
            {
                if (_members[index] is not { } member) return;
                quadrant.IsChecked = member.IsOn; // Home Assistant's reply, not the click, decides what's on
                _ = HaActions.QuickActionAsync(member);
            };
            Grid.SetRow(quadrant, i / 2);
            Grid.SetColumn(quadrant, i % 2);
            _quadrants[i] = quadrant;
            QuadrantGrid.Children.Add(quadrant);
        }
    }

    public void Configure(TileConfig config, double cornerRadius)
    {
        _memberIds = config.GroupEntityIds ?? (IReadOnlyList<string>)Array.Empty<string>();
        RootBorder.CornerRadius = new CornerRadius(cornerRadius);
    }

    /// <summary>One member changed — the quadrants are cheap enough to all be refreshed from the session's current states.</summary>
    public void Update(HaEntityState state)
    {
        var states = HaSession.Client?.States;

        // Quadrants fill in order, skipping members HA no longer knows about, so a vanished entity
        // doesn't leave a hole in the middle of the tile.
        var present = new List<HaEntityState>(_memberIds.Count);
        foreach (var id in _memberIds)
        {
            if (id == state.EntityId) present.Add(state);
            else if (states is not null && states.TryGetValue(id, out var member)) present.Add(member);
        }

        for (var i = 0; i < _quadrants.Length; i++)
        {
            _members[i] = i < present.Count ? present[i] : null;
            _quadrants[i].IsVisible = _members[i] is not null;
            if (_members[i] is { } shown) Show(_quadrants[i], shown);
        }
    }

    private static void Show(ToggleButton quadrant, HaEntityState state)
    {
        var label = HaEntityDisplay.LabelFor(state);
        var stack = new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 4,
        };
        stack.Children.Add(new PathIcon
        {
            Data = TileIcons.GeometryFor(HaEntityDisplay.IconFor(state)),
            Width = 16,
            Height = 16,
            HorizontalAlignment = HorizontalAlignment.Center,
        });
        stack.Children.Add(new TextBlock
        {
            Text = label,
            Classes = { "caption" },
            TextTrimming = TextTrimming.CharacterEllipsis,
            HorizontalAlignment = HorizontalAlignment.Center,
        });

        quadrant.Content = stack;
        quadrant.IsChecked = state.IsOn;
        quadrant.SetTileName(label, label);
    }
}
