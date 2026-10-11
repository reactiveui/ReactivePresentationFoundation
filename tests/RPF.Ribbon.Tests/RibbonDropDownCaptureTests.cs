// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;

namespace RPF.Ribbon.Tests;

/// <summary>
/// Tests how the drop down of a menu button holds the mouse capture: it takes the capture when it opens, closes when the capture goes to
/// something outside, and leaves the capture alone while a context menu of the button is open.
/// </summary>
[NotInParallel]
public sealed class RibbonDropDownCaptureTests
{
    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The width and the height of the element outside of the drop down.</summary>
    private const double OutsideSize = 20;

    /// <summary>The label of the button.</summary>
    private const string Label = "Paste";

    /// <summary>The name of the type of the data of a context menu event.</summary>
    private const string ContextMenuEventArgsTypeName = "System.Windows.Controls.ContextMenuEventArgs";

    /// <summary>Verifies the drop down takes the mouse capture when it opens and gives it up when it closes.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TheDropDownTakesTheCaptureWhenItOpens()
    {
        var (window, button, _) = Show();

        button.IsDropDownOpen = true;
        var captured = RibbonMenuScene.PumpUntil(() => ReferenceEquals(Mouse.Captured, button));
        button.IsDropDownOpen = false;
        var released = !ReferenceEquals(Mouse.Captured, button);
        window.Close();

        await Assert.That(captured).IsTrue();
        await Assert.That(released).IsTrue();
    }

    /// <summary>Verifies the drop down closes when the capture goes to an element outside of it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CaptureGoingOutsideClosesTheDropDown()
    {
        var (window, button, outside) = Show();
        button.IsDropDownOpen = true;
        _ = RibbonMenuScene.PumpUntil(() => ReferenceEquals(Mouse.Captured, button));

        _ = Mouse.Capture(outside, CaptureMode.Element);
        RibbonMenuScene.Pump();
        var isOpen = button.IsDropDownOpen;
        _ = Mouse.Capture(null);
        window.Close();

        await Assert.That(isOpen).IsFalse();
    }

    /// <summary>Verifies a capture that is lost altogether is taken back, and the drop down stays open.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CaptureLostAltogetherIsTakenBack()
    {
        var (window, button, _) = Show();
        button.IsDropDownOpen = true;
        _ = RibbonMenuScene.PumpUntil(() => ReferenceEquals(Mouse.Captured, button));

        RibbonMenuScene.LoseCaptureWithNoActiveSource(window);
        RibbonMenuScene.Pump();
        var state = (button.IsDropDownOpen, ReferenceEquals(Mouse.Captured, button));
        button.IsDropDownOpen = false;
        window.Close();

        await Assert.That(state).IsEqualTo((true, true));
    }

    /// <summary>
    /// Verifies a loss of the capture is ignored while a context menu of the button is open, and that the drop down takes the capture back
    /// when the context menu closes.
    /// </summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ContextMenuKeepsTheDropDownOpenAndReturnsTheCapture()
    {
        var (window, button, _) = Show();
        button.IsDropDownOpen = true;
        _ = RibbonMenuScene.PumpUntil(() => ReferenceEquals(Mouse.Captured, button));

        RaiseContextMenuEvent(button, true);
        _ = Mouse.Capture(null);
        RibbonMenuScene.Pump();
        var whileOpen = (button.IsDropDownOpen, Mouse.Captured is null);

        RaiseContextMenuEvent(button, false);
        var returned = RibbonMenuScene.PumpUntil(() => ReferenceEquals(Mouse.Captured, button));
        var afterClose = button.IsDropDownOpen;
        button.IsDropDownOpen = false;
        window.Close();

        await Assert.That(whileOpen).IsEqualTo((true, true));
        await Assert.That(returned).IsTrue();
        await Assert.That(afterClose).IsTrue();
    }

    /// <summary>Raises the event of a context menu that opens or closes on an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="opening">True to raise the event of a context menu that opens, false for one that closes.</param>
    private static void RaiseContextMenuEvent(UIElement element, bool opening)
    {
        var type = typeof(ContextMenu).Assembly.GetType(ContextMenuEventArgsTypeName)!;
        var args = (RoutedEventArgs)Activator.CreateInstance(type, BindingFlags.NonPublic | BindingFlags.Instance, null, [element, opening], null)!;
        args.RoutedEvent = opening ? FrameworkElement.ContextMenuOpeningEvent : FrameworkElement.ContextMenuClosingEvent;
        args.Source = element;
        element.RaiseEvent(args);
    }

    /// <summary>Shows a menu button next to an element that can take the capture.</summary>
    /// <returns>The window, the button and the other element.</returns>
    private static (Window Window, RibbonMenuButton Button, Border Outside) Show()
    {
        var button = new RibbonMenuButton { Label = Label };
        _ = button.Items.Add(new RibbonMenuItem { Header = "Cut" });
        var outside = new Border { Width = OutsideSize, Height = OutsideSize, Background = System.Windows.Media.Brushes.Red };
        var panel = new StackPanel();
        _ = panel.Children.Add(button);
        _ = panel.Children.Add(outside);
        var window = new Window { Content = panel, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        RibbonMenuScene.Pump();
        return (window, button, outside);
    }
}
