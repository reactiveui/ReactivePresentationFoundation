// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the tool tips that the keyboard focus and Ctrl+Shift+F10 open, and the opening and closing events.</summary>
public sealed partial class ToolTipServiceTests
{
    /// <summary>The initial delay that the tests use when they do not set one, in milliseconds.</summary>
    private const int DefaultFocusDelay = 1000;

    /// <summary>The delay after which a tool tip opens on keyboard focus, in milliseconds.</summary>
    private const int FocusDelay = 30;

    /// <summary>The time that a tool tip stays open, in milliseconds.</summary>
    private const int KeyboardDuration = 70;

    /// <summary>The number of times the opening event is raised in the cancel test: once cancelled and once not.</summary>
    private const int TwoOpenings = 2;

    /// <summary>Keyboard focus opens the tool tip of the element after the initial delay and closes it on a focus change.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyboardFocusOpensTheToolTipAfterTheInitialDelay()
    {
        var result = await OnUiThread(static (unusedFactory, clock) =>
        {
            var (owner, first, second) = CreatePair();
            ToolTipService.SetInitialShowDelay(first, FocusDelay);
            SetKeyboardModality(true);
            _ = first.Focus();
            clock.Advance(FocusDelay - 1);
            var early = ToolTipService.GetIsOpen(first);
            clock.Advance(1);
            var shown = ToolTipService.GetIsOpen(first);
            _ = second.Focus();
            var closed = !ToolTipService.GetIsOpen(first);
            owner.Close();
            return (early, shown, closed);
        });
        await Assert.That(result.early).IsFalse();
        await Assert.That(result.shown).IsTrue();
        await Assert.That(result.closed).IsTrue();
    }

    /// <summary>A focus change that the mouse caused does not open a tool tip.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PointerFocusDoesNotOpenTheToolTip()
    {
        var result = await OnUiThread(static (unusedFactory, clock) =>
        {
            var (owner, first, _) = CreatePair();
            ToolTipService.SetInitialShowDelay(first, FocusDelay);
            SetKeyboardModality(false);
            _ = first.Focus();
            clock.Advance(FocusDelay);
            var open = ToolTipService.GetIsOpen(first);
            owner.Close();
            return open;
        });
        await Assert.That(result).IsFalse();
    }

    /// <summary>The attached property of the owner decides first, then the tool tip itself, whether keyboard focus opens the tool tip.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShowsToolTipOnKeyboardFocusIsReadFromTheOwnerAndTheToolTip()
    {
        var result = await OnUiThread(static (unusedFactory, clock) =>
        {
            var (owner, first, second) = CreatePair();
            ToolTipService.SetShowsToolTipOnKeyboardFocus(first, false);
            second.ToolTip = new ToolTip { Content = HelpContent, ShowsToolTipOnKeyboardFocus = false };
            SetKeyboardModality(true);
            _ = first.Focus();
            clock.Advance(DefaultFocusDelay);
            var ownerOff = ToolTipService.GetIsOpen(first);
            _ = second.Focus();
            clock.Advance(DefaultFocusDelay);
            var toolTipOff = ToolTipService.GetIsOpen(second);
            ToolTipService.SetShowsToolTipOnKeyboardFocus(second, true);
            _ = first.Focus();
            _ = second.Focus();
            clock.Advance(DefaultFocusDelay);
            var ownerWins = ToolTipService.GetIsOpen(second);
            owner.Close();
            return (ownerOff, toolTipOff, ownerWins);
        });
        await Assert.That(result.ownerOff).IsFalse();
        await Assert.That(result.toolTipOff).IsFalse();
        await Assert.That(result.ownerWins).IsTrue();
    }

    /// <summary>Ctrl+Shift+F10 opens the tool tip of the focused element at once and a second press closes it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShortcutTogglesTheToolTipOfTheFocusedElement()
    {
        var result = await OnUiThread(static (unusedFactory, unusedClock) =>
        {
            var (owner, first, _) = CreatePair();
            SetKeyboardModality(false);
            _ = first.Focus();
            var opened = PressShortcut(first);
            var open = ToolTipService.GetIsOpen(first);
            var closed = PressShortcut(first);
            var stillOpen = ToolTipService.GetIsOpen(first);
            owner.Close();
            return (opened, open, closed, stillOpen);
        });
        await Assert.That(result.opened).IsTrue();
        await Assert.That(result.open).IsTrue();
        await Assert.That(result.closed).IsTrue();
        await Assert.That(result.stillOpen).IsFalse();
    }

    /// <summary>The shortcut does not handle the key for an element without a tool tip.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShortcutIsIgnoredWithoutAToolTip()
    {
        var result = await OnUiThread(static (unusedFactory, unusedClock) =>
        {
            var (owner, first, _) = CreatePair();
            first.ClearValue(FrameworkElement.ToolTipProperty);
            _ = first.Focus();
            var handled = PressShortcut(first);
            owner.Close();
            return handled;
        });
        await Assert.That(result).IsFalse();
    }

    /// <summary>A tool tip that the keyboard opened closes after the show duration and when the Ctrl key is pressed and released alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyboardToolTipClosesAfterTheDurationAndOnCtrl()
    {
        var result = await OnUiThread(static (unusedFactory, clock) =>
        {
            var (owner, first, _) = CreatePair();
            ToolTipService.SetShowDuration(first, KeyboardDuration);
            _ = first.Focus();
            _ = PressShortcut(first);
            clock.Advance(KeyboardDuration - 1);
            var before = ToolTipService.GetIsOpen(first);
            clock.Advance(1);
            var expired = !ToolTipService.GetIsOpen(first);
            _ = PressShortcut(first);
            _ = Raise(first, Keyboard.KeyDownEvent, Key.LeftCtrl, ModifierKeys.Control);
            _ = Raise(first, Keyboard.KeyUpEvent, Key.LeftCtrl, ModifierKeys.None);
            var ctrlClosed = !ToolTipService.GetIsOpen(first);
            owner.Close();
            return (before, expired, ctrlClosed);
        });
        await Assert.That(result.before).IsTrue();
        await Assert.That(result.expired).IsTrue();
        await Assert.That(result.ctrlClosed).IsTrue();
    }

    /// <summary>A tool tip that the keyboard opened is placed below its element, not at the mouse.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeyboardToolTipIsMarkedAsFromTheKeyboardWhileOpen()
    {
        var result = await OnUiThread(static (unusedFactory, unusedClock) =>
        {
            var (owner, first, _) = CreatePair();
            var tip = new ToolTip { Content = HelpContent };
            first.ToolTip = tip;
            _ = first.Focus();
            _ = PressShortcut(first);
            var fromKeyboard = IsFromKeyboard(tip);
            _ = PressShortcut(first);
            var cleared = !IsFromKeyboard(tip);
            owner.Close();
            return (fromKeyboard, cleared);
        });
        await Assert.That(result.fromKeyboard).IsTrue();
        await Assert.That(result.cleared).IsTrue();
    }

    /// <summary>The opening and closing events are raised for the tool tip of the keyboard, and a handler of the opening event can cancel it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpeningAndClosingEventsAreRaisedAndOpeningCanCancel()
    {
        var result = await OnUiThread(static (unusedFactory, unusedClock) =>
        {
            var (owner, first, _) = CreatePair();
            var opening = 0;
            var closing = 0;
            var cancel = true;
            first.ToolTipOpening += (_, e) =>
            {
                opening++;
                e.Handled = cancel;
            };
            first.ToolTipClosing += (_, _) => closing++;
            _ = first.Focus();
            _ = PressShortcut(first);
            var cancelled = !ToolTipService.GetIsOpen(first) && opening == 1 && closing == 0;
            cancel = false;
            _ = PressShortcut(first);
            var open = ToolTipService.GetIsOpen(first);
            _ = PressShortcut(first);
            owner.Close();
            return (cancelled, open, opening, closing);
        });
        await Assert.That(result.cancelled).IsTrue();
        await Assert.That(result.open).IsTrue();
        await Assert.That(result.opening).IsEqualTo(TwoOpenings);
        await Assert.That(result.closing).IsEqualTo(1);
    }

    /// <summary>The opening and closing events are raised for the tool tip that the mouse opens as well.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpeningAndClosingEventsAreRaisedForHover()
    {
        var result = await OnUiThread(static (unusedFactory, clock) =>
        {
            var (owner, first, _) = CreatePair();
            var opening = 0;
            var closing = 0;
            first.ToolTipOpening += (_, _) => opening++;
            first.ToolTipClosing += (_, _) => closing++;
            ToolTipService.SetInitialShowDelay(first, FocusDelay);
            PopupPresentationRuntime.NotifyPointerMoved(owner, new(HoverCoordinate, HoverCoordinate));
            clock.Advance(FocusDelay);
            var whileOpen = (opening, closing);
            PopupPresentationRuntime.NotifyPointerExited(owner);
            owner.Close();
            return (whileOpen, opening, closing);
        });
        await Assert.That(result.whileOpen.opening).IsEqualTo(1);
        await Assert.That(result.whileOpen.closing).IsEqualTo(0);
        await Assert.That(result.closing).IsEqualTo(1);
    }

    /// <summary>Creates a window of two buttons that have tool tips.</summary>
    /// <returns>The window and the two buttons.</returns>
    private static (Window Owner, Button First, Button Second) CreatePair()
    {
        var first = new Button { ToolTip = FirstContent, Width = TargetWidth, Height = TargetHeight };
        var second = new Button { ToolTip = SecondContent, Width = TargetWidth, Height = TargetHeight };
        var panel = new StackPanel { Orientation = Orientation.Horizontal };
        _ = panel.Children.Add(first);
        _ = panel.Children.Add(second);
        var owner = new Window { Content = panel, Width = AdjacentPanelWidth, Height = TargetHeight };
        owner.Show();
        return (owner, first, second);
    }

    /// <summary>Tells the keyboard whether the most recent input came from the keyboard or from a pointer.</summary>
    /// <param name="keyboard">True for keyboard input.</param>
    private static void SetKeyboardModality(bool keyboard) =>
        typeof(Keyboard).GetMethod(keyboard ? "NotifyKeyboardInput" : "NotifyPointerInput", BindingFlags.NonPublic | BindingFlags.Static)!.Invoke(null, null);

    /// <summary>Reads whether the keyboard opened a tool tip.</summary>
    /// <param name="toolTip">The tool tip.</param>
    /// <returns>True when the keyboard opened the tool tip.</returns>
    private static bool IsFromKeyboard(ToolTip toolTip) =>
        (bool)typeof(ToolTip).GetProperty("FromKeyboard", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(toolTip)!;

    /// <summary>Presses Ctrl+Shift+F10 on an element.</summary>
    /// <param name="source">The element that has the focus.</param>
    /// <returns>Whether the key press was handled.</returns>
    private static bool PressShortcut(UIElement source) =>
        Raise(source, Keyboard.KeyDownEvent, Key.F10, ModifierKeys.Control | ModifierKeys.Shift);

    /// <summary>Raises a key event through the input manager.</summary>
    /// <param name="source">The element that has the focus.</param>
    /// <param name="routedEvent">The key event.</param>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    /// <returns>Whether the key press was handled.</returns>
    private static bool Raise(UIElement source, RoutedEvent routedEvent, Key key, ModifierKeys modifiers)
    {
        KeyEventArgs args = new(key, modifiers) { RoutedEvent = routedEvent, Source = source };
        _ = InputManager.Current.ProcessInput(args);
        return args.Handled;
    }
}
