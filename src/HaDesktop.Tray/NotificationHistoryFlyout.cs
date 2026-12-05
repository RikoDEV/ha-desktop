using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using HaDesktop.Tray.Localization;

namespace HaDesktop.Tray;

/// <summary>Popup showing the last few notifications received from Home Assistant, opened from the flyout's bell button.</summary>
public static class NotificationHistoryFlyout
{
    public static void Show(Control anchor, IReadOnlyList<NotificationHistoryEntry> entries)
    {
        Control body;
        if (entries.Count == 0)
        {
            body = DetailFlyoutControls.Card(
                new PathIcon { Data = TileIcons.GeometryFor("bell"), Width = 24, Height = 24, Classes = { "secondary" }, HorizontalAlignment = HorizontalAlignment.Center },
                new TextBlock { Text = Loc.Instance.Tr("NotificationHistory.Empty"), Classes = { "caption", "secondary" }, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center });
        }
        else
        {
            var list = new StackPanel { Spacing = 4 };
            foreach (var entry in entries.Take(10))
            {
                var parts = new StackPanel { Spacing = 2 };
                if (!string.IsNullOrEmpty(entry.Title))
                    parts.Children.Add(new TextBlock { Text = entry.Title, Classes = { "bodyStrong" }, TextWrapping = TextWrapping.Wrap });
                parts.Children.Add(new TextBlock { Text = entry.Message, Classes = { "body" }, TextWrapping = TextWrapping.Wrap });
                parts.Children.Add(new TextBlock { Text = entry.ReceivedAt.ToString("g"), Classes = { "caption", "tertiary" } });
                list.Children.Add(new Border { Classes = { "card", "compact" }, Child = parts });
            }

            body = new ScrollViewer { Content = list, MaxHeight = 360 };
        }

        DetailFlyoutControls.Show(anchor, Loc.Instance.Tr("NotificationHistory.Title"), "bell", null, DetailFlyoutControls.Width, body);
    }
}
