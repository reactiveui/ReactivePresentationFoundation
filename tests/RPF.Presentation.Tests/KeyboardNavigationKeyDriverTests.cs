// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using static RPF.Presentation.Tests.KeyboardNavigationFixtures;

namespace RPF.Presentation.Tests;

/// <summary>
/// Verifies the key driver of the keyboard navigation: as in WPF, an unhandled key down of Tab or an arrow key, post-processed by the
/// input manager, moves focus from the element that received the key and is marked handled when focus moved.
/// </summary>
[NotInParallel]
[TUnit.Core.Executors.TestExecutor<DispatcherTestExecutor>]
public sealed class KeyboardNavigationKeyDriverTests
{
    /// <summary>The column of the second row of a grid of buttons.</summary>
    private const double SecondColumn = 100;

    /// <summary>The row of the second row of a grid of buttons.</summary>
    private const double SecondRow = 100;

    /// <summary>The offset that places a button far from the others.</summary>
    private const double FarOffset = 300;

    /// <summary>Stores the previous global text measurement provider.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions for the text box and clears focus.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new AccessTextTestTextMeasurer();
        _ = Keyboard.Focus(null);
    }

    /// <summary>Restores the text measurement provider and clears focus.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>ProcessInput of WPF: an unhandled Tab key down navigates to the next tab stop and the key is marked handled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnhandledTabKeyDownMovesFocusToTheNextTabStopAndMarksTheKeyHandled()
    {
        var panel = new StackPanel();
        var first = Stack(panel);
        var second = Stack(panel);
        _ = Stack(panel);
        _ = Arrange(panel);
        _ = first.Focus();

        var key = Press(first, Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(second);
        await Assert.That(key.Handled).IsTrue();
    }

    /// <summary>Navigate of WPF: Shift with Tab requests the previous tab stop.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShiftTabMovesFocusToThePreviousTabStop()
    {
        var panel = new StackPanel();
        var first = Stack(panel);
        var second = Stack(panel);
        _ = Arrange(panel);
        _ = second.Focus();

        var key = Press(second, Key.Tab, ModifierKeys.Shift);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(first);
        await Assert.That(key.Handled).IsTrue();
    }

    /// <summary>Navigate of WPF: Control with Tab follows ControlTabNavigation, so a group that navigates Once is entered at one element only.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ControlTabFollowsTheControlTabNavigationOfTheContainers()
    {
        var root = new StackPanel();
        var before = Stack(root);
        var group = new StackPanel();
        var groupFirst = Stack(group);
        var groupSecond = Stack(group);
        KeyboardNavigation.SetControlTabNavigation(group, KeyboardNavigationMode.Once);
        _ = root.Children.Add(group);
        var after = Stack(root);
        _ = Arrange(root);
        _ = before.Focus();

        _ = Press(Key.Tab, ModifierKeys.Control);
        var enteredGroup = Keyboard.FocusedElement;
        _ = Press(Key.Tab, ModifierKeys.Control);
        var leftGroup = Keyboard.FocusedElement;

        await Assert.That(enteredGroup).IsSameReferenceAs(groupFirst);
        await Assert.That(leftGroup).IsSameReferenceAs(after);
        await Assert.That(groupSecond.IsKeyboardFocused).IsFalse();
    }

    /// <summary>Navigate of WPF: without Control, Tab ignores ControlTabNavigation and visits every element of the group.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PlainTabVisitsTheElementsOfAGroupThatControlTabNavigatesOnce()
    {
        var group = new StackPanel();
        var groupFirst = Stack(group);
        var groupSecond = Stack(group);
        KeyboardNavigation.SetControlTabNavigation(group, KeyboardNavigationMode.Once);
        _ = Arrange(group);
        _ = groupFirst.Focus();

        _ = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(groupSecond);
    }

    /// <summary>GetNextInDirection of WPF: each arrow key moves focus to the nearest element in its direction.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrowKeysMoveFocusToTheNearestElementInTheirDirection()
    {
        var canvas = new Canvas();
        var topLeft = Place(canvas, 0, 0);
        var topRight = Place(canvas, SecondColumn, 0);
        var bottomLeft = Place(canvas, 0, SecondRow);
        var bottomRight = Place(canvas, SecondColumn, SecondRow);
        _ = Arrange(canvas);
        _ = topLeft.Focus();

        var right = Press(Key.Right);
        var afterRight = Keyboard.FocusedElement;
        _ = Press(Key.Down);
        var afterDown = Keyboard.FocusedElement;
        _ = Press(Key.Left);
        var afterLeft = Keyboard.FocusedElement;
        _ = Press(Key.Up);
        var afterUp = Keyboard.FocusedElement;

        await Assert.That(right.Handled).IsTrue();
        await Assert.That(afterRight).IsSameReferenceAs(topRight);
        await Assert.That(afterDown).IsSameReferenceAs(bottomRight);
        await Assert.That(afterLeft).IsSameReferenceAs(bottomLeft);
        await Assert.That(afterUp).IsSameReferenceAs(topLeft);
    }

    /// <summary>ProcessInput of WPF: a key that the focused element handled is not navigated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AKeyThatTheFocusedElementHandledDoesNotNavigate()
    {
        var canvas = new Canvas();
        var left = Place(canvas, 0, 0);
        _ = Place(canvas, SecondColumn, 0);
        _ = Arrange(canvas);
        left.KeyDown += static (_, e) => e.Handled = true;
        _ = left.Focus();

        _ = Press(Key.Right);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(left);
    }

    /// <summary>TextBox: the arrow keys move the caret, so the text box handles them before the post-process stage and focus stays.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrowKeyInATextBoxMovesTheCaretAndNotTheFocus()
    {
        var canvas = new Canvas();
        var editor = new TextBox { Width = ButtonWidth, Height = ButtonHeight, Text = "ab" };
        _ = canvas.Children.Add(editor);
        _ = Place(canvas, SecondColumn, 0);
        _ = Arrange(canvas);
        _ = editor.Focus();
        editor.CaretIndex = 0;

        var key = Press(Key.Right);

        await Assert.That(key.Handled).IsTrue();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(editor);
        await Assert.That(editor.CaretIndex).IsEqualTo(1);
    }

    /// <summary>Navigate of WPF: an arrow key with no element in its direction leaves the key unhandled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnArrowKeyWithNoElementInItsDirectionLeavesTheKeyUnhandled()
    {
        var canvas = new Canvas();
        var left = Place(canvas, 0, 0);
        _ = Place(canvas, SecondColumn, 0);
        _ = Arrange(canvas);
        _ = left.Focus();

        var key = Press(Key.Up);

        await Assert.That(key.Handled).IsFalse();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(left);
    }

    /// <summary>DirectionalNavigation Cycle of WPF: the arrow key wraps to the opposite edge of the container.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnArrowKeyWrapsInAContainerThatCyclesDirectionalNavigation()
    {
        var canvas = new Canvas();
        var left = Place(canvas, 0, 0);
        var right = Place(canvas, SecondColumn, 0);
        KeyboardNavigation.SetDirectionalNavigation(canvas, KeyboardNavigationMode.Cycle);
        _ = Arrange(canvas);
        _ = right.Focus();

        _ = Press(Key.Right);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(left);
    }

    /// <summary>DirectionalNavigation Contained of WPF: the arrow key stops at the edge of the container and is not handled.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AnArrowKeyStopsAtTheEdgeOfAContainedContainer()
    {
        var outer = new Canvas();
        var inner = new Canvas();
        Canvas.SetLeft(inner, 0);
        Canvas.SetTop(inner, 0);
        var contained = Place(inner, 0, 0);
        KeyboardNavigation.SetDirectionalNavigation(inner, KeyboardNavigationMode.Contained);
        _ = outer.Children.Add(inner);
        _ = Place(outer, FarOffset, 0);
        _ = Arrange(outer);
        _ = contained.Focus();

        var key = Press(Key.Right);

        await Assert.That(key.Handled).IsFalse();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(contained);
    }

    /// <summary>ProcessInput of WPF: only Tab and the arrow keys navigate, other keys leave focus and the event alone.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KeysOtherThanTabAndTheArrowKeysDoNotNavigate()
    {
        var panel = new StackPanel();
        var first = Stack(panel);
        _ = Stack(panel);
        _ = Arrange(panel);
        _ = first.Focus();

        var key = Press(Key.A);

        await Assert.That(key.Handled).IsFalse();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(first);
    }

    /// <summary>Navigate of WPF: Tab past the last stop of the root wraps around to the first one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TabPastTheLastStopWrapsToTheFirstStop()
    {
        var panel = new StackPanel();
        var first = Stack(panel);
        var last = Stack(panel);
        _ = Arrange(panel);
        _ = last.Focus();

        var key = Press(Key.Tab);

        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(first);
        await Assert.That(key.Handled).IsTrue();
    }

    /// <summary>ScrollViewer.OnKeyDown of WPF: a scroll viewer that holds the focused element moves focus to its neighbor in the viewport before the post-process stage.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ScrollViewerMovesFocusToTheNeighborInTheViewportWithTheArrowKey()
    {
        var canvas = new Canvas { Width = Surface, Height = Surface };
        var upper = Place(canvas, 0, 0);
        var lower = Place(canvas, 0, SecondRow);
        var viewer = new ScrollViewer { Content = canvas, Width = Surface, Height = Surface };
        _ = Arrange(viewer);
        _ = upper.Focus();

        var key = Press(Key.Down);

        await Assert.That(key.Handled).IsTrue();
        await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(lower);
    }
}
