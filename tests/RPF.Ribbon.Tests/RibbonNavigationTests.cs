// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls.Ribbon;
using System.Windows.Input;
using static RPF.Ribbon.Tests.RibbonTabScene;

namespace RPF.Ribbon.Tests;

/// <summary>Tests the keyboard navigation of the ribbon: Ctrl with the left and right arrow keys moves through the toolbar, the tab headers and the groups.</summary>
[NotInParallel]
public sealed class RibbonNavigationTests
{
    /// <summary>Verifies Ctrl with the right arrow key moves from the header of the selected tab through the groups of the tab, and then to the toolbar and back to the header.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ControlRightMovesThroughTheRibbon() => OnFreshThread(static async () =>
    {
        using var scene = CreateScene(out var first, out var second, out var toolBarButton);
        var ribbon = scene.Ribbon;
        var header = (RibbonTabHeader)GetInternal<RibbonTabHeaderItemsControl>(ribbon, nameof(RibbonTabHeaderItemsControl)).ItemContainerGenerator.ContainerFromIndex(0)!;
        _ = header.Focus();
        var onHeader = Keyboard.FocusedElement == header;
        var pressed = Press(header, Key.Right);
        var inFirst = (pressed.Handled, first.IsKeyboardFocusWithin);
        _ = Press((UIElement)Keyboard.FocusedElement, Key.Right);
        var inSecond = (second.IsKeyboardFocusWithin, first.IsKeyboardFocusWithin);
        _ = Press((UIElement)Keyboard.FocusedElement, Key.Right);
        var inToolBar = toolBarButton.IsKeyboardFocusWithin;
        _ = Press((UIElement)Keyboard.FocusedElement, Key.Right);
        var backOnHeader = Keyboard.FocusedElement == header;

        await Assert.That(onHeader).IsTrue();
        await Assert.That(inFirst).IsEqualTo((true, true));
        await Assert.That(inSecond).IsEqualTo((true, false));
        await Assert.That(inToolBar).IsTrue();
        await Assert.That(backOnHeader).IsTrue();
    });

    /// <summary>Verifies Ctrl with the left arrow key moves the other way: from the header to the toolbar, to the last group, and to the group before.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task ControlLeftMovesTheOtherWay() => OnFreshThread(static async () =>
    {
        using var scene = CreateScene(out var first, out var second, out var toolBarButton);
        var ribbon = scene.Ribbon;
        var header = (RibbonTabHeader)GetInternal<RibbonTabHeaderItemsControl>(ribbon, nameof(RibbonTabHeaderItemsControl)).ItemContainerGenerator.ContainerFromIndex(0)!;
        _ = header.Focus();
        _ = Press(header, Key.Left);
        var inToolBar = toolBarButton.IsKeyboardFocusWithin;
        _ = Press((UIElement)Keyboard.FocusedElement, Key.Left);
        var inSecond = second.IsKeyboardFocusWithin;
        _ = Press((UIElement)Keyboard.FocusedElement, Key.Left);
        var inFirst = first.IsKeyboardFocusWithin;
        _ = Press((UIElement)Keyboard.FocusedElement, Key.Left);
        var backOnHeader = Keyboard.FocusedElement == header;

        await Assert.That(inToolBar).IsTrue();
        await Assert.That(inSecond).IsTrue();
        await Assert.That(inFirst).IsTrue();
        await Assert.That(backOnHeader).IsTrue();
    });

    /// <summary>Verifies the arrow keys without Ctrl, and Ctrl with other keys, do nothing, and the keys are not handled.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task OtherKeysDoNothing() => OnFreshThread(static async () =>
    {
        using var scene = CreateScene(out var first, out _, out _);
        var header = (RibbonTabHeader)GetInternal<RibbonTabHeaderItemsControl>(scene.Ribbon, nameof(RibbonTabHeaderItemsControl)).ItemContainerGenerator.ContainerFromIndex(0)!;
        _ = header.Focus();
        var plain = Press(header, Key.Right, ModifierKeys.None);
        var other = Press(header, Key.A);
        var stays = (Keyboard.FocusedElement == header, first.IsKeyboardFocusWithin);

        await Assert.That(plain.Handled).IsFalse();
        await Assert.That(other.Handled).IsFalse();
        await Assert.That(stays).IsEqualTo((true, false));
    });

    /// <summary>Verifies Escape gives the keyboard focus back, which the ribbon does not keep.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public Task EscapeGivesTheFocusBack() => OnFreshThread(static async () =>
    {
        using var scene = CreateScene(out var first, out _, out _);
        var button = (RibbonButton)first.Items[0]!;
        _ = button.Focus();
        var focused = button.IsKeyboardFocusWithin;
        _ = Press(button, Key.Escape, ModifierKeys.None);
        var released = scene.Ribbon.IsKeyboardFocusWithin;

        await Assert.That(focused).IsTrue();
        await Assert.That(released).IsFalse();
    });

    /// <summary>Verifies key tip mode gives the keyboard focus to the header of the selected tab, and leaving key tip mode gives it up again.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task KeyTipModeFocusesTheSelectedHeader()
    {
        var (focused, restored) = await KeyTipScene.Run(static () =>
        {
            var ribbon = new System.Windows.Controls.Ribbon.Ribbon();
            _ = ribbon.Items.Add(new RibbonTab { Header = "Home", KeyTip = "H" });
            _ = ribbon.Items.Add(new RibbonTab { Header = "Insert", KeyTip = "I" });
            using var scene = new KeyTipScene(ribbon);
            scene.Target = ribbon;
            KeyTipScene.Pump();
            scene.Window.UpdateLayout();
            KeyTipScene.Pump();
            var header = (RibbonTabHeader)GetInternal<RibbonTabHeaderItemsControl>(ribbon, nameof(RibbonTabHeaderItemsControl)).ItemContainerGenerator.ContainerFromIndex(0)!;
            _ = scene.Press(Key.F10);
            _ = scene.Release(Key.F10);
            var onHeader = Keyboard.FocusedElement == header;
            _ = scene.Press(Key.Escape);
            return (onHeader, ribbon.IsKeyboardFocusWithin);
        });

        await Assert.That(focused).IsTrue();
        await Assert.That(restored).IsFalse();
    }

    /// <summary>Creates a ribbon with a tab that has two groups, each with a button, and a toolbar with a button.</summary>
    /// <param name="first">The first group.</param>
    /// <param name="second">The second group.</param>
    /// <param name="toolBarButton">The button of the toolbar.</param>
    /// <returns>The scene.</returns>
    private static RibbonScene CreateScene(out RibbonGroup first, out RibbonGroup second, out RibbonButton toolBarButton)
    {
        first = new() { Header = "One" };
        _ = first.Items.Add(new RibbonButton { Label = "One" });
        second = new() { Header = "Two" };
        _ = second.Items.Add(new RibbonButton { Label = "Two" });
        var tab = new RibbonTab { Header = "Home" };
        _ = tab.Items.Add(first);
        _ = tab.Items.Add(second);
        var toolBar = new RibbonQuickAccessToolBar();
        toolBarButton = new RibbonButton { Label = "Quick" };
        _ = toolBar.Items.Add(toolBarButton);
        var ribbon = new System.Windows.Controls.Ribbon.Ribbon { QuickAccessToolBar = toolBar };
        _ = ribbon.Items.Add(tab);
        _ = ribbon.Items.Add(new RibbonTab { Header = "Insert" });
        return RibbonScene.Show(ribbon);
    }

    /// <summary>Raises a key press on an element.</summary>
    /// <param name="target">The element.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifier keys that are held.</param>
    /// <returns>The event data.</returns>
    private static KeyEventArgs Press(UIElement target, Key key, ModifierKeys modifiers = ModifierKeys.Control)
    {
        var args = new KeyEventArgs(key, modifiers) { RoutedEvent = Keyboard.KeyDownEvent, Source = target };
        target.RaiseEvent(args);
        return args;
    }
}
