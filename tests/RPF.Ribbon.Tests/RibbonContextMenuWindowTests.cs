// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;
using RPF.Presentation;
using WpfRibbon = System.Windows.Controls.Ribbon.Ribbon;

namespace RPF.Ribbon.Tests;

/// <summary>Opens the context menu of ribbon controls in a shown window, which is presented by a host without an operating system window.</summary>
[NotInParallel]
public sealed class RibbonContextMenuWindowTests
{
    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 150;

    /// <summary>The place of the mouse pointer in the window, on both axes.</summary>
    private const double Pointer = 10;

    /// <summary>
    /// Verifies closing the menu dismisses the popups around a placement target that is in a ribbon and inside an open popup, and
    /// raises nothing for a target that is in no popup.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ClosingTheMenuDismissesThePopupsAroundItsTarget()
    {
        var anchor = new Button();
        var outside = new Button();
        SetRibbon(outside, new());
        var content = new StackPanel();
        _ = content.Children.Add(anchor);
        _ = content.Children.Add(outside);
        var window = new Window { Content = content, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        PopupPresentationRuntime.NotifyPointerMoved(window, new(Pointer, Pointer));
        var target = new Button();
        SetRibbon(target, new());
        var popup = new Popup { Child = target, PlacementTarget = anchor, IsOpen = true };
        List<RibbonDismissPopupMode> dismissed = [];
        RibbonControlService.AddDismissPopupHandler(target, (_, e) => dismissed.Add(e.DismissMode));
        RibbonControlService.AddDismissPopupHandler(outside, (_, e) => dismissed.Add(e.DismissMode));
        var menu = new RibbonContextMenu { PlacementTarget = target };
        _ = menu.Items.Add(new RibbonMenuItem { Header = "Paste" });

        menu.IsOpen = true;
        var opened = (menu.IsOpen, dismissed.Count);
        menu.IsOpen = false;
        var afterClose = dismissed.ToArray();

        menu.PlacementTarget = outside;
        menu.IsOpen = true;
        menu.IsOpen = false;
        var outsideAPopup = dismissed.Count;
        popup.IsOpen = false;
        window.Close();

        await Assert.That(opened).IsEqualTo((true, 0));
        await Assert.That(afterClose).IsEquivalentTo([RibbonDismissPopupMode.Always]);
        await Assert.That(outsideAPopup).IsEqualTo(1);
    }

    /// <summary>Verifies Escape closes the menu and leaves the popups around its placement target open.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EscapeClosesTheMenuOnly()
    {
        var anchor = new Button();
        var window = new Window { Content = anchor, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        PopupPresentationRuntime.NotifyPointerMoved(window, new(Pointer, Pointer));
        var target = new Button();
        SetRibbon(target, new());
        var popup = new Popup { Child = target, PlacementTarget = anchor, IsOpen = true };
        var dismissed = 0;
        RibbonControlService.AddDismissPopupHandler(target, (_, _) => dismissed++);
        var menu = new RibbonContextMenu { PlacementTarget = target };
        _ = menu.Items.Add(new RibbonMenuItem { Header = "Paste" });

        menu.IsOpen = true;
        menu.RaiseEvent(new KeyEventArgs(Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent });
        var closed = (menu.IsOpen, popup.IsOpen, dismissed);
        popup.IsOpen = false;
        window.Close();

        await Assert.That(closed).IsEqualTo((false, true, 0));
    }

    /// <summary>Makes an element part of a ribbon.</summary>
    /// <param name="element">The element.</param>
    /// <param name="ribbon">The ribbon.</param>
    private static void SetRibbon(DependencyObject element, WpfRibbon ribbon) =>
        _ = typeof(RibbonControlService).GetMethod(nameof(SetRibbon), BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, [element, ribbon]);
}
