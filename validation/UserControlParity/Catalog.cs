// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace UserControlParity;

/// <summary>Describes one user control snapshot: its name, host size and the control to render.</summary>
/// <param name="Name">The snapshot file name without extension.</param>
/// <param name="Width">The host width in device-independent units.</param>
/// <param name="Height">The host height in device-independent units.</param>
/// <param name="Create">Creates the control to render.</param>
public sealed record CatalogEntry(string Name, double Width, double Height, Func<FrameworkElement> Create);

/// <summary>Provides the controls rendered by both the native WPF and the portable RPF snapshot runs.</summary>
public static class Catalog
{
    /// <summary>Gets the controls in snapshot order.</summary>
    /// <returns>The catalog entries.</returns>
    public static IReadOnlyList<CatalogEntry> Entries { get; } =
    [
        new("rectangle", 200, 120, () => new Rectangle { Width = 160, Height = 80, Fill = Brushes.SteelBlue, Stroke = Brushes.Black, StrokeThickness = 4, RadiusX = 12, RadiusY = 12 }),
        new("ellipse", 200, 120, () => new Ellipse { Width = 160, Height = 80, Fill = Brushes.Goldenrod, Stroke = Brushes.DarkRed, StrokeThickness = 3 }),
        new("path", 200, 120, () => new Path { Data = new EllipseGeometry(new Point(80, 40), 70, 30), Fill = Brushes.MediumSeaGreen, Stroke = Brushes.Navy, StrokeThickness = 2 }),
        new("tickbar", 220, 40, () => new TickBar { Width = 200, Height = 24, Minimum = 0, Maximum = 10, TickFrequency = 1, Fill = Brushes.Black, Placement = TickBarPlacement.Top }),
        new("bulletdecorator", 200, 60, () => new BulletDecorator { Bullet = new Ellipse { Width = 16, Height = 16, Fill = Brushes.Crimson }, Child = new Rectangle { Height = 40, Fill = Brushes.LightSteelBlue } }),
        new("tabpanel", 240, 40, CreateTabPanel),
        new("toolbaroverflowpanel", 200, 120, CreateOverflowPanel),
        new("statusbar", 240, 40, CreateStatusBar),
    ];

    /// <summary>Creates a tab panel with three coloured headers laid out side by side.</summary>
    /// <returns>The tab panel.</returns>
    private static FrameworkElement CreateTabPanel()
    {
        var panel = new TabPanel();
        panel.Children.Add(new Border { Width = 70, Height = 30, Background = Brushes.LightCoral });
        panel.Children.Add(new Border { Width = 70, Height = 30, Background = Brushes.LightGreen });
        panel.Children.Add(new Border { Width = 70, Height = 30, Background = Brushes.LightBlue });
        return panel;
    }

    /// <summary>Creates a wrapping overflow panel holding six coloured items.</summary>
    /// <returns>The overflow panel.</returns>
    private static FrameworkElement CreateOverflowPanel()
    {
        var panel = new ToolBarOverflowPanel { WrapWidth = 120 };
        Brush[] colours = [Brushes.Orange, Brushes.Purple, Brushes.Teal, Brushes.Gold, Brushes.Gray, Brushes.Brown];
        foreach (var colour in colours)
        {
            panel.Children.Add(new Border { Width = 50, Height = 30, Background = colour });
        }

        return panel;
    }

    /// <summary>Creates a status bar holding two items with coloured content.</summary>
    /// <returns>The status bar.</returns>
    private static FrameworkElement CreateStatusBar()
    {
        var bar = new StatusBar();
        bar.Items.Add(new StatusBarItem { Content = new Border { Width = 80, Height = 20, Background = Brushes.Khaki } });
        bar.Items.Add(new StatusBarItem { Content = new Border { Width = 80, Height = 20, Background = Brushes.PaleVioletRed } });
        return bar;
    }
}
