// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;
using static RPF.Ribbon.Tests.RibbonTabScene;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the minimized ribbon: the popup that shows the groups, the clicks on the tab headers, the mouse wheel and the collapsing of the ribbon in a small window.</summary>
[NotInParallel]
public sealed class RibbonMinimizeTests
{
    /// <summary>A header of a tab.</summary>
    private const string Home = "Home";

    /// <summary>A header of a second tab.</summary>
    private const string Insert = "Insert";

    /// <summary>A header of a third tab.</summary>
    private const string View = "View";

    /// <summary>The name of the part that shows the groups below the headers.</summary>
    private const string MainHostName = "mainItemsPresenterHost";

    /// <summary>The name of the part that shows the groups in the popup of a minimized ribbon.</summary>
    private const string PopupHostName = "popupItemsPresenterHost";

    /// <summary>The name of the border around the groups.</summary>
    private const string GroupsBorderName = "groupsBorder";

    /// <summary>The name of the border that draws the background of the ribbon.</summary>
    private const string BackgroundBorderName = "BackgroundBorder";

    /// <summary>The name of the popup that shows the groups of a minimized ribbon.</summary>
    private const string PopupName = "PART_ITEMSPRESENTERPOPUP";

    /// <summary>The name of the part that shows the headers of the tabs.</summary>
    private const string HeadersName = "TabHeaderItemsControl";

    /// <summary>The name of the property that holds the tab header items control.</summary>
    private const string HeadersPropertyName = "RibbonTabHeaderItemsControl";

    /// <summary>The number of clicks of a double click.</summary>
    private const int DoubleClick = 2;

    /// <summary>The number of clicks of a triple click.</summary>
    private const int TripleClick = 3;

    /// <summary>The wheel delta of one notch, which moves toward the next tab.</summary>
    private const int Notch = -120;

    /// <summary>A wheel delta that is below the threshold that changes the tab.</summary>
    private const int SmallDelta = -60;

    /// <summary>The width of the window of a collapsed ribbon.</summary>
    private const double SmallWidth = 250;

    /// <summary>The height of the window of a collapsed ribbon.</summary>
    private const double SmallHeight = 200;

    /// <summary>The width the popup of a minimized ribbon takes beyond the ribbon: the width of its shadow.</summary>
    private const double ShadowWidth = 5;

    /// <summary>Verifies a minimized ribbon takes the groups out of its place and shows them in the popup, and a ribbon that is not minimized has them back.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task MinimizingMovesTheGroupsIntoThePopup() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home }, new RibbonTab { Header = Insert });
        var ribbon = scene.Ribbon;
        var main = Find<ContentControl>(ribbon, MainHostName);
        var popupHost = Find<ContentControl>(ribbon, PopupHostName);
        var groups = Find<Border>(ribbon, GroupsBorderName);
        var background = Find<Border>(ribbon, BackgroundBorderName);
        var maximized = (main.Content == groups, popupHost.Content is null, main.Visibility, background.BorderThickness);
        ribbon.IsMinimized = true;
        scene.Layout();
        var minimized = (main.Content is null, popupHost.Content == groups, main.Visibility, background.BorderThickness);
        ribbon.IsMinimized = false;
        scene.Layout();
        var restored = (main.Content == groups, popupHost.Content is null, main.Visibility, background.BorderThickness);

        await Assert.That(maximized).IsEqualTo((true, true, Visibility.Visible, default(Thickness)));
        await Assert.That(minimized).IsEqualTo((true, true, Visibility.Collapsed, new Thickness(0, 0, 0, 1)));
        await Assert.That(restored).IsEqualTo(maximized);
    });

    /// <summary>Verifies a ribbon whose tabs are not generated cannot be minimized, and its drop down opens only while it is minimized.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task MinimizingNeedsGeneratedTabsAndADropDownNeedsMinimizing() => OnFreshThread(static async () =>
    {
        var ribbon = new WpfRibbon { IsMinimized = true };
        var notGenerated = ribbon.IsMinimized;
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home });
        scene.Ribbon.IsDropDownOpen = true;
        scene.Layout();
        var notMinimized = scene.Ribbon.IsDropDownOpen;
        scene.Ribbon.IsMinimized = true;
        scene.Ribbon.IsDropDownOpen = true;
        scene.Layout();
        var open = scene.Ribbon.IsDropDownOpen;
        scene.Ribbon.IsMinimized = false;
        var closed = scene.Ribbon.IsDropDownOpen;

        await Assert.That(notGenerated).IsFalse();
        await Assert.That(notMinimized).IsFalse();
        await Assert.That(open).IsTrue();
        await Assert.That(closed).IsFalse();
    });

    /// <summary>Verifies the popup of a minimized ribbon opens and closes with the drop down, shows the groups, and has the width of the ribbon and its shadow.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheDropDownOpensThePopup() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home }, new RibbonTab { Header = Insert });
        var ribbon = scene.Ribbon;
        var popup = Find<Popup>(ribbon, PopupName);
        var background = Find<Border>(ribbon, BackgroundBorderName);
        ribbon.IsMinimized = true;
        scene.Layout();
        var closed = (popup.IsOpen, ribbon.IsDropDownOpen);
        ribbon.IsDropDownOpen = true;
        scene.Layout();
        var open = (popup.IsOpen, background.BorderThickness, popup.Width);
        ribbon.IsDropDownOpen = false;
        scene.Layout();
        var shut = popup.IsOpen;
        popup.IsOpen = true;
        scene.Layout();
        var fromPopup = ribbon.IsDropDownOpen;

        var (isOpen, thickness, width) = open;

        await Assert.That(closed).IsEqualTo((false, false));
        await Assert.That(isOpen).IsTrue();
        await Assert.That(thickness).IsEqualTo(default(Thickness));
        await Assert.That(width).IsEqualTo(RibbonScene.Width + ShadowWidth);
        await Assert.That(shut).IsFalse();
        await Assert.That(fromPopup).IsTrue();
    });

    /// <summary>Verifies the clicks on the header of a tab: a single click selects the tab and opens a minimized ribbon, a double click minimizes or restores, a triple click toggles.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ClicksOnTheHeadersSelectAndMinimize() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home }, new RibbonTab { Header = Insert });
        var ribbon = scene.Ribbon;
        var headers = GetInternal<RibbonTabHeaderItemsControl>(ribbon, HeadersPropertyName);
        var first = (RibbonTabHeader)headers.ItemContainerGenerator.ContainerFromIndex(0)!;
        var second = (RibbonTabHeader)headers.ItemContainerGenerator.ContainerFromIndex(1)!;
        Click(second, 1);
        var selected = (ribbon.SelectedIndex, ribbon.IsMinimized);
        Click(second, DoubleClick);
        Click(second, DoubleClick);
        var minimized = (ribbon.IsMinimized, ribbon.IsDropDownOpen);
        Click(first, 1);
        var opened = (ribbon.SelectedIndex, ribbon.IsDropDownOpen);
        Click(first, 1);
        var toggled = ribbon.IsDropDownOpen;
        Click(first, DoubleClick);
        var restored = (ribbon.IsMinimized, ribbon.IsDropDownOpen);
        Click(first, 1);
        Click(first, TripleClick);
        var tripled = (ribbon.IsMinimized, ribbon.IsDropDownOpen);

        await Assert.That(selected).IsEqualTo((1, false));
        await Assert.That(minimized).IsEqualTo((true, false));
        await Assert.That(opened).IsEqualTo((0, true));
        await Assert.That(toggled).IsFalse();
        await Assert.That(restored).IsEqualTo((false, false));
        await Assert.That(tripled).IsEqualTo((true, false));
    });

    /// <summary>Verifies a click on the header of a contextual tab group opens the ribbon and selects the first visible tab of the group.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task AGroupHeaderClickOpensTheRibbon() => OnFreshThread(static async () =>
    {
        var group = new RibbonContextualTabGroup { Header = View, Visibility = Visibility.Visible };
        var contextual = new RibbonTab { Header = Insert, ContextualTabGroupHeader = View };
        using var scene = RibbonContextualScene.Create([new RibbonTab { Header = Home }, contextual], group);
        scene.Ribbon.IsMinimized = true;
        _ = Call(scene.Ribbon, "NotifyMouseClickedOnContextualTabGroup", group);
        var result = (scene.Ribbon.IsMinimized, contextual.IsSelected);

        await Assert.That(result).IsEqualTo((false, true));
    });

    /// <summary>Verifies a press outside the popup and the tab headers closes the drop down, and a press on a header does not.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task APressOutsideClosesTheDropDown() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home }, new RibbonTab { Header = Insert });
        var ribbon = scene.Ribbon;
        ribbon.IsMinimized = true;
        scene.Layout();
        ribbon.IsDropDownOpen = true;
        scene.Layout();
        var headers = GetInternal<RibbonTabHeaderItemsControl>(ribbon, HeadersPropertyName);
        var open = ribbon.IsDropDownOpen;
        Press((UIElement)headers.ItemContainerGenerator.ContainerFromIndex(0)!);
        var onHeaders = ribbon.IsDropDownOpen;
        Press(Find<Border>(ribbon, BackgroundBorderName));
        var outside = ribbon.IsDropDownOpen;

        await Assert.That((open, onHeaders, outside)).IsEqualTo((true, true, false));
    });

    /// <summary>Verifies the request to dismiss the popups closes the drop down, and a selection while it is open keeps it open.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheDropDownIsDismissedByTheEventAndKeptBySelecting() => OnFreshThread(static async () =>
    {
        var first = new RibbonTab { Header = Home };
        using var scene = RibbonScene.Create(first, new RibbonTab { Header = Insert });
        var ribbon = scene.Ribbon;
        ribbon.IsMinimized = true;
        scene.Layout();
        ribbon.IsDropDownOpen = true;
        scene.Layout();
        ribbon.SelectedIndex = 1;
        scene.Layout();
        var selected = (ribbon.SelectedIndex, ribbon.IsDropDownOpen);
        first.RaiseEvent(new RibbonDismissPopupEventArgs());
        var dismissed = ribbon.IsDropDownOpen;

        await Assert.That(selected).IsEqualTo((1, true));
        await Assert.That(dismissed).IsFalse();
    });

    /// <summary>Verifies the mouse wheel selects the next or the previous tab once enough of it turned, and does nothing in a minimized ribbon.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task TheMouseWheelSelectsTheNeighbourTab() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home }, new RibbonTab { Header = Insert }, new RibbonTab { Header = View });
        var ribbon = scene.Ribbon;
        var small = Wheel(ribbon, SmallDelta);
        var afterSmall = (ribbon.SelectedIndex, small.Handled);
        _ = Wheel(ribbon, SmallDelta);
        var afterTwo = ribbon.SelectedIndex;
        _ = Wheel(ribbon, Notch);
        var afterNotch = ribbon.SelectedIndex;
        _ = Wheel(ribbon, -Notch);
        _ = Wheel(ribbon, -Notch);
        var back = ribbon.SelectedIndex;
        _ = Wheel(ribbon, -Notch);
        var atStart = ribbon.SelectedIndex;
        ribbon.IsMinimized = true;
        var minimized = Wheel(ribbon, Notch);
        var untouched = (ribbon.SelectedIndex, minimized.Handled);

        await Assert.That(afterSmall).IsEqualTo((0, true));
        await Assert.That(afterTwo).IsEqualTo(1);
        await Assert.That(afterNotch).IsEqualTo(DoubleClick);
        await Assert.That(back).IsEqualTo(0);
        await Assert.That(atStart).IsEqualTo(0);
        await Assert.That(untouched).IsEqualTo((0, false));
    });

    /// <summary>Verifies a window that is too small collapses the ribbon, which raises the collapsed event and hides its parts, and a larger window expands it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ASmallWindowCollapsesTheRibbon() => OnFreshThread(static async () =>
    {
        using var scene = RibbonScene.Create(new RibbonTab { Header = Home });
        var ribbon = scene.Ribbon;
        List<string> events = [];
        ribbon.Collapsed += (_, _) => events.Add(nameof(WpfRibbon.Collapsed));
        ribbon.Expanded += (_, _) => events.Add(nameof(WpfRibbon.Expanded));
        var wide = ribbon.IsCollapsed;
        scene.Window.Width = SmallWidth;
        scene.Layout();
        var main = Find<ContentControl>(ribbon, MainHostName);
        var headers = Find<RibbonTabHeaderItemsControl>(ribbon, HeadersName);
        var narrow = (ribbon.IsCollapsed, ribbon.Visibility, main.Visibility, headers.Visibility);
        scene.Window.Width = RibbonScene.Width;
        scene.Window.Height = SmallHeight;
        scene.Layout();
        var low = ribbon.IsCollapsed;
        scene.Window.Height = RibbonScene.Height;
        scene.Layout();
        var restored = (ribbon.IsCollapsed, ribbon.Visibility);

        await Assert.That(wide).IsFalse();
        await Assert.That(narrow).IsEqualTo((true, Visibility.Collapsed, Visibility.Collapsed, Visibility.Collapsed));
        await Assert.That(low).IsTrue();
        await Assert.That(restored).IsEqualTo((false, Visibility.Visible));
        await Assert.That(events).IsEquivalentTo([nameof(WpfRibbon.Collapsed), nameof(WpfRibbon.Expanded)]);
    });

    /// <summary>Raises a click on a tab header.</summary>
    /// <param name="header">The header.</param>
    /// <param name="clicks">The number of clicks of the series that this click ends.</param>
    private static void Click(RibbonTabHeader header, int clicks)
    {
        var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = UIElement.MouseLeftButtonDownEvent, Source = header };
        typeof(MouseButtonEventArgs).GetProperty(nameof(MouseButtonEventArgs.ClickCount))!.SetValue(args, clicks);
        header.RaiseEvent(args);
    }

    /// <summary>Raises the press of the left mouse button on an element, as the tunneling event that the ribbon sees first.</summary>
    /// <param name="element">The element.</param>
    private static void Press(UIElement element)
    {
        var args = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left) { RoutedEvent = UIElement.PreviewMouseDownEvent, Source = element };
        element.RaiseEvent(args);
    }

    /// <summary>Raises a turn of the mouse wheel on the ribbon.</summary>
    /// <param name="ribbon">The ribbon.</param>
    /// <param name="delta">The delta.</param>
    /// <returns>The event data.</returns>
    private static MouseWheelEventArgs Wheel(WpfRibbon ribbon, int delta)
    {
        var args = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, delta) { RoutedEvent = UIElement.PreviewMouseWheelEvent, Source = ribbon };
        ribbon.RaiseEvent(args);
        return args;
    }
}
