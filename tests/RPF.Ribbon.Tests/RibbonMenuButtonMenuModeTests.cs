// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;

namespace RPF.Ribbon.Tests;

/// <summary>Tests that a ribbon menu button uses the menu mode of its menu base as WPF does: it enters it when the focus comes within, and leaves and pops it when the focus leaves.</summary>
[NotInParallel]
public sealed class RibbonMenuButtonMenuModeTests
{
    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The label of the button.</summary>
    private const string Label = "Paste";

    /// <summary>The binding flags of the internal members.</summary>
    private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Instance;

    /// <summary>Verifies opening the drop down puts the button in menu mode and tells the input manager.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OpeningTheDropDownEntersAndPushesMenuMode()
    {
        var (window, _, button) = Show();
        var before = (InMenuMode(button), PushedMenuMode(button));

        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var opened = (InMenuMode(button), PushedMenuMode(button), button.IsKeyboardFocusWithin);
        window.Close();

        await Assert.That(before).IsEqualTo((false, false));
        await Assert.That(opened).IsEqualTo((true, true, true));
    }

    /// <summary>Verifies the focus leaving the button leaves menu mode and pops what was pushed.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FocusLeavingTheButtonLeavesAndPopsMenuMode()
    {
        var (window, other, button) = Show();
        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var opened = (InMenuMode(button), PushedMenuMode(button));

        button.IsDropDownOpen = false;
        _ = other.Focus();
        RibbonMenuScene.Pump();
        var left = (InMenuMode(button), PushedMenuMode(button), button.IsKeyboardFocusWithin);
        window.Close();

        await Assert.That(opened).IsEqualTo((true, true));
        await Assert.That(left).IsEqualTo((false, false, false));
    }

    /// <summary>Verifies leaving menu mode with the keyboard gives the focus back to the element that had it before the button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LeavingMenuModeRestoresThePreviousFocus()
    {
        var (window, other, button) = Show();

        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();
        var focusInButton = button.IsKeyboardFocusWithin;
        _ = typeof(MenuBase).GetMethod("KeyboardLeaveMenuMode", Internal)!.Invoke(button, null);
        RibbonMenuScene.Pump();
        var restored = (ReferenceEquals(Keyboard.FocusedElement, other), InMenuMode(button), PushedMenuMode(button));
        window.Close();

        await Assert.That(focusInButton).IsTrue();
        await Assert.That(restored).IsEqualTo((true, false, false));
    }

    /// <summary>Verifies Escape after mouse input closes the drop down, and the focus that leaves the closed popup takes the button out of menu mode and pops it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EscapeClosesTheDropDownAndLeavesMenuMode()
    {
        var (window, _, button) = Show();
        MarkMostRecentInput(keyboard: false);
        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();

        var escape = new KeyEventArgs(Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent, Source = button };
        button.RaiseEvent(escape);
        RibbonMenuScene.Pump();
        var state = (escape.Handled, button.IsDropDownOpen, InMenuMode(button), PushedMenuMode(button), button.IsKeyboardFocusWithin);
        window.Close();

        await Assert.That(state).IsEqualTo((true, false, false, false, false));
    }

    /// <summary>Verifies Escape keeps the focus in the button when the keyboard is the most recent input device, as WPF does.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task EscapeAfterKeyboardInputKeepsTheFocusInTheButton()
    {
        var (window, _, button) = Show();
        MarkMostRecentInput(keyboard: true);
        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();

        var escape = new KeyEventArgs(Key.Escape) { RoutedEvent = Keyboard.KeyDownEvent, Source = button };
        button.RaiseEvent(escape);
        RibbonMenuScene.Pump();
        var state = (escape.Handled, button.IsDropDownOpen, button.IsKeyboardFocusWithin);
        window.Close();

        await Assert.That(state).IsEqualTo((true, false, true));
    }

    /// <summary>Verifies the Alt key closes the open drop down by dismissing the popups and leaves menu mode once the focus left.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task AltDismissesTheDropDownAndTheFocusLeavingLeavesMenuMode()
    {
        var (window, other, button) = Show();
        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();

        var alt = new KeyEventArgs(Key.LeftAlt, ModifierKeys.Alt) { RoutedEvent = Keyboard.KeyDownEvent, Source = button };
        _ = typeof(KeyEventArgs).GetMethod("MarkSystem", Internal)!.Invoke(alt, null);
        button.RaiseEvent(alt);
        RibbonMenuScene.Pump();
        var dismissed = (alt.Handled, button.IsDropDownOpen);
        _ = other.Focus();
        RibbonMenuScene.Pump();
        var left = (InMenuMode(button), PushedMenuMode(button));
        window.Close();

        await Assert.That(dismissed).IsEqualTo((true, false));
        await Assert.That(left).IsEqualTo((false, false));
    }

    /// <summary>Verifies the focus moving inside the button, from the toggle button to an item, does not leave menu mode.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FocusMovingInsideTheButtonKeepsMenuMode()
    {
        var (window, _, button) = Show();
        button.IsDropDownOpen = true;
        RibbonMenuScene.Pump();

        var first = (RibbonMenuItem)button.ItemContainerGenerator.ContainerFromIndex(0)!;
        _ = first.Focus();
        RibbonMenuScene.Pump();
        var onItem = (ReferenceEquals(Keyboard.FocusedElement, first), InMenuMode(button), PushedMenuMode(button));
        window.Close();

        await Assert.That(onItem).IsEqualTo((true, true, true));
    }

    /// <summary>Makes the mouse or the keyboard the most recent input device of this thread, which decides whether Escape keeps the focus.</summary>
    /// <param name="keyboard">Whether the keyboard is the most recent input device.</param>
    private static void MarkMostRecentInput(bool keyboard) =>
        typeof(Keyboard).GetMethod(keyboard ? "NotifyKeyboardInput" : "NotifyPointerInput", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, null);

    /// <summary>Reads whether a button is in menu mode.</summary>
    /// <param name="button">The button.</param>
    /// <returns>True when it is.</returns>
    private static bool InMenuMode(RibbonMenuButton button) => (bool)typeof(MenuBase).GetProperty("IsMenuMode", Internal)!.GetValue(button)!;

    /// <summary>Reads whether a button told the input manager that menu mode started.</summary>
    /// <param name="button">The button.</param>
    /// <returns>True when it did.</returns>
    private static bool PushedMenuMode(RibbonMenuButton button) => (bool)typeof(MenuBase).GetProperty("HasPushedMenuMode", Internal)!.GetValue(button)!;

    /// <summary>Shows a focusable button and a ribbon menu button with two items in a window, and focuses the focusable button, then the ribbon menu button, as clicking them does.</summary>
    /// <returns>The window, the button that is not a ribbon menu button, and the ribbon menu button.</returns>
    private static (Window Window, Button Other, RibbonMenuButton Button) Show()
    {
        var other = new Button { Content = "Other" };
        var button = new RibbonMenuButton { Label = Label };
        _ = button.Items.Add(new RibbonMenuItem { Header = "Cut" });
        _ = button.Items.Add(new RibbonMenuItem { Header = "Copy" });
        var panel = new StackPanel();
        _ = panel.Children.Add(other);
        _ = panel.Children.Add(button);
        var window = new Window { Content = panel, Width = WindowWidth, Height = WindowHeight };
        window.Show();
        RibbonMenuScene.Pump();
        _ = other.Focus();
        _ = button.Focus();
        RibbonMenuScene.Pump();
        return (window, other, button);
    }
}
