// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the screen a drop down of the ribbon is held to: the whole monitor of a menu button, the work area of the monitor of a menu item.</summary>
[NotInParallel]
public sealed class RibbonDropDownScreenBoundsTests
{
    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The side of each monitor.</summary>
    private const double MonitorSize = 2000;

    /// <summary>The height of the panel along the bottom of the first monitor.</summary>
    private const double PanelHeight = 100;

    /// <summary>The name of the field that holds the screen of the drop down.</summary>
    private const string ScreenBoundsField = "_screenBounds";

    /// <summary>Verifies the drop down of a menu button is held to the whole monitor, which includes the panel.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MenuButtonUsesTheWholeMonitor()
    {
        var button = new RibbonMenuButton { Label = "Paste" };
        _ = button.Items.Add(new RibbonMenuItem { Header = "Cut" });
        var window = Show(button);

        button.IsDropDownOpen = true;
        var reported = RibbonMenuScene.PumpUntil(() => Read(button) != default);
        var bounds = Read(button);
        button.IsDropDownOpen = false;
        window.Close();

        await Assert.That(reported).IsTrue();
        await Assert.That(bounds).IsEqualTo(new(0, 0, MonitorSize, MonitorSize));
    }

    /// <summary>Verifies the drop down of a menu item is held to the work area of the monitor, which leaves the panel out.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MenuItemUsesTheWorkAreaOfTheMonitor()
    {
        var item = new RibbonMenuItem { Header = "Cut" };
        _ = item.Items.Add(new RibbonMenuItem { Header = "Special" });
        var button = new RibbonMenuButton { Label = "Paste" };
        _ = button.Items.Add(item);
        var window = Show(button);

        button.IsDropDownOpen = true;
        _ = RibbonMenuScene.PumpUntil(() => Read(button) != default);
        item.IsSubmenuOpen = true;
        var reported = RibbonMenuScene.PumpUntil(() => Read(item) != default);
        var bounds = Read(item);
        item.IsSubmenuOpen = false;
        button.IsDropDownOpen = false;
        window.Close();

        await Assert.That(reported).IsTrue();
        await Assert.That(bounds).IsEqualTo(new(0, 0, MonitorSize, MonitorSize - PanelHeight));
    }

    /// <summary>Shows a control in a window of a desktop with two monitors, the first of which has a panel along its bottom edge.</summary>
    /// <param name="content">The control.</param>
    /// <returns>The window.</returns>
    private static Window Show(UIElement content)
    {
        var window = new Window { Content = content, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        var host = RibbonTestSetup.Hosts.Find(window)!;
        host.Monitors.Add((new(0, 0, MonitorSize, MonitorSize), new(0, 0, MonitorSize, MonitorSize - PanelHeight)));
        host.Monitors.Add((new(MonitorSize, 0, MonitorSize, MonitorSize), new(MonitorSize, 0, MonitorSize, MonitorSize)));
        RibbonMenuScene.Pump();
        return window;
    }

    /// <summary>Reads the screen a drop down remembered.</summary>
    /// <param name="control">The menu button or the menu item.</param>
    /// <returns>The screen; empty before the drop down found it.</returns>
    private static Rect Read(Control control) =>
        (Rect)control.GetType().GetField(ScreenBoundsField, BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(control)!;
}
