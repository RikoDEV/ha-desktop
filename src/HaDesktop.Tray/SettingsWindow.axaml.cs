using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using FluentAvalonia.UI.Controls;
using FluentAvalonia.UI.Windowing;
using HaDesktop.Tray.Settings;

namespace HaDesktop.Tray;

/// <summary>The title bar, search box and navigation around the pages in Settings/.</summary>
public partial class SettingsWindow : FAAppWindow
{
    private readonly List<FANavigationViewItem> _navItems;

    public SettingsWindow()
    {
        InitializeComponent();
        WindowMaterial.Apply(this, AcrylicSurface, SolidSurface);

        // Only Windows lets the app draw into the title bar; elsewhere the system's own stays, above the search box.
        if (OperatingSystem.IsWindows())
        {
            TitleBar.ExtendsContentIntoTitleBar = true;
            TitleBar.Height = 48;
        }
        else
        {
            TitlePanel.IsVisible = CaptionSpace.IsVisible = false;
        }

        _navItems = Nav.MenuItems.Concat(Nav.FooterMenuItems).Cast<FANavigationViewItem>().ToList();
        var icons = new[] { "Connection", "Tiles", "Appearance", "Sensors", "System", "Notifications", "About" };
        for (var i = 0; i < _navItems.Count; i++)
            _navItems[i].IconSource = SettingsIcons.Source(icons[i]);

        Nav.SelectionChanged += (_, e) =>
        {
            if (e.SelectedItem is FANavigationViewItem item) ShowPage(_navItems.IndexOf(item));
        };
        // The pane toggle is only needed once the pane has collapsed.
        Nav.DisplayModeChanged += (_, e) => Nav.IsPaneToggleButtonVisible = e.DisplayMode != FANavigationViewDisplayMode.Expanded;
        Nav.IsPaneToggleButtonVisible = false;
        SizeChanged += (_, e) => TitlePanel.IsVisible = OperatingSystem.IsWindows() && e.NewSize.Width >= 760;
        Nav.SelectedItem = _navItems[0];

        SetUpSearch();
    }

    private void ShowPage(int index)
    {
        for (var i = 0; i < PageHost.Children.Count; i++)
            PageHost.Children[i].IsVisible = i == index;

        PageScroller.Offset = default;
        if (index >= 0) _ = Motion.EnterAsync(PageHost.Children[index], 0, 16, Motion.Normal);
    }

    private sealed record SearchResult(string Text, string Page, int PageIndex, Control Target)
    {
        public override string ToString() => Text;
    }

    private void SetUpSearch()
    {
        SearchBox.ItemTemplate = new FuncDataTemplate<SearchResult>((result, _) => new StackPanel
        {
            Children =
            {
                new TextBlock { Text = result?.Text, Classes = { "body" } },
                new TextBlock { Text = result?.Page, Classes = { "caption", "secondary" } },
            },
        });
        // Collected as the user types: labels change with the language, and some rows only exist once connected.
        SearchBox.AsyncPopulator = (_, _) => Task.FromResult<IEnumerable<object>>(CollectSearchResults());
        SearchBox.DropDownClosed += (_, _) => OpenSearchResult();
        SearchBox.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) OpenSearchResult();
        };
    }

    private List<SearchResult> CollectSearchResults()
    {
        var results = new List<SearchResult>();
        for (var i = 0; i < PageHost.Children.Count; i++)
        {
            var page = _navItems[i].Content?.ToString() ?? "";
            foreach (var control in PageHost.Children[i].GetLogicalDescendants().OfType<Control>())
            {
                var text = control switch
                {
                    FASettingsExpander expander => expander.Header as string,
                    FASettingsExpanderItem item => item.Content as string,
                    _ => null,
                };
                if (!string.IsNullOrWhiteSpace(text)) results.Add(new SearchResult(text, page, i, control));
            }
        }
        return results;
    }

    private void OpenSearchResult()
    {
        if (SearchBox.SelectedItem is not SearchResult result) return;

        SearchBox.SelectedItem = null;
        Nav.SelectedItem = _navItems[result.PageIndex];
        foreach (var expander in result.Target.GetLogicalAncestors().OfType<FASettingsExpander>())
            expander.IsExpanded = true;

        // After the page has been shown and laid out, so there is a position to scroll to.
        Dispatcher.UIThread.Post(() =>
        {
            SearchBox.Text = "";
            result.Target.BringIntoView();
            result.Target.Focus(NavigationMethod.Directional);
        }, DispatcherPriority.Background);
    }
}
