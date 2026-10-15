// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DesktopControlLab;

/// <summary>Builds the same nested desktop menu for the standalone lab and dashboard-owned lab.</summary>
public partial class MainWindow
{
    /// <summary>Creates ordinary WPF menu items over the lab's existing bounded commands.</summary>
    /// <returns>The menu shared unchanged by the Microsoft and portable builds.</returns>
    private Menu CreateMenu()
    {
        const int MenuGap = 12;
        const int TopLevelWidth = 64;
        var menu = new Menu { Background = Brushes.White, Foreground = Brushes.Black, Margin = new(0, 0, 0, MenuGap) };
        var lab = MenuEntry("Lab");
        lab.Width = TopLevelWidth;
        lab.Items.Add(MenuAction("Media and 3D lab", OpenMediaLab));
        var runs = MenuEntry("Run");
        runs.Items.Add(MenuAction("Responsiveness", () => StartRun(false)));
        runs.Items.Add(MenuAction("Memory", () => StartRun(true)));
        runs.Items.Add(MenuAction("Background updates", StartBackgroundRun));
        lab.Items.Add(runs);
        lab.Items.Add(MenuAction("Stop runs", StopRuns));
        lab.Items.Add(new Separator());
        lab.Items.Add(MenuAction("Close lab", Close));
        var view = MenuEntry("View");
        view.Width = TopLevelWidth;
        var activity = MenuEntry("Show activity");
        activity.IsCheckable = true;
        activity.IsChecked = true;
        activity.StaysOpenOnClick = true;
        activity.Click += (_, _) => _activity.Visibility = activity.IsChecked ? Visibility.Visible : Visibility.Collapsed;
        view.Items.Add(activity);
        view.Items.Add(new MenuItem { Header = "Export unavailable", IsEnabled = false, Background = Brushes.White });
        menu.Items.Add(lab);
        menu.Items.Add(view);
        return menu;
    }

    /// <summary>Creates one explicitly readable shared command item.</summary>
    /// <param name="header">The visible label.</param>
    /// <param name="action">The existing lab operation.</param>
    /// <returns>The ordinary WPF command item.</returns>
    private static MenuItem MenuAction(string header, Action action)
    {
        var item = MenuEntry(header);
        item.Command = new LabCommand(action);
        return item;
    }

    /// <summary>Creates one explicitly readable shared menu header.</summary>
    /// <param name="header">The visible label.</param>
    /// <returns>The ordinary WPF item.</returns>
    private static MenuItem MenuEntry(string header) => new()
    {
        Header = header,
        Background = Brushes.White,
        Foreground = Brushes.Black,
        Width = 220,
    };
}
