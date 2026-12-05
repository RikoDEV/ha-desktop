using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace HaDesktop.Tray;

/// <summary>How one entity looks in a list: its icon, its name and its id. Shared by every list entities are chosen from.</summary>
internal static class EntityRow
{
    public static Control Build(string iconKey, string name, string entityId)
    {
        var text = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new TextBlock { Text = name, Classes = { "body" }, TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Text = entityId, Classes = { "caption", "secondary" }, TextTrimming = TextTrimming.CharacterEllipsis },
            },
        };
        Grid.SetColumn(text, 1);

        return new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("Auto,*"),
            ColumnSpacing = 12,
            Children = { new PathIcon { Data = TileIcons.GeometryFor(iconKey), Width = 16, Height = 16, VerticalAlignment = VerticalAlignment.Center }, text },
        };
    }
}
