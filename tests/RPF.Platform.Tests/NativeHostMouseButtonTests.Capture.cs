// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Verifies that mouse capture decides who receives the presses and releases of every button.</summary>
public sealed partial class NativeHostMouseButtonTests
{
    /// <summary>The pointer coordinate over the second half of the content.</summary>
    private const float SecondHalf = 30;

    /// <summary>The number that halves the extent of the window.</summary>
    private const double Halves = 2;

    /// <summary>The number of events a right press and release raise on one element.</summary>
    private const int RightClickEvents = 8;

    /// <summary>A right press and release go to the element that holds the capture, though the pointer is over another one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapturedElementReceivesRightButtonWherever()
    {
        var first = new List<string>();
        var second = new List<string>();
        var captured = false;
        WithHost(
            static () => CreateColumns(),
            (host, content) =>
            {
                var panel = (Grid)content;
                Record(panel.Children[0], first);
                Record(panel.Children[1], second);
                captured = Mouse.Capture((IInputElement)panel.Children[0]);
                Send(host, PressKind, RightButton, SecondHalf);
                Send(host, ReleaseKind, RightButton, SecondHalf);
                _ = Mouse.Capture(null);
            });

        await Assert.That(captured).IsTrue();
        await Assert.That(second.Count).IsEqualTo(0);
        await Assert.That(first.Count).IsEqualTo(RightClickEvents);
        await Assert.That(first[0]).IsEqualTo("PreviewMouseDown Right Pressed");
    }

    /// <summary>A left press and release over an element that takes no focus go to the element that holds the capture, which is told that the input was outside it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapturedElementReceivesLeftButtonOverAnElementThatTakesNoFocus()
    {
        var first = new List<string>();
        var second = new List<string>();
        var outside = 0;
        WithHost(
            static () => CreateColumns(),
            (host, content) =>
            {
                var panel = (Grid)content;
                Record(panel.Children[0], first);
                Record(panel.Children[1], second);
                Mouse.AddPreviewMouseDownOutsideCapturedElementHandler(panel.Children[0], (_, _) => outside++);
                _ = Mouse.Capture((IInputElement)panel.Children[0]);
                Send(host, PressKind, LeftButton, SecondHalf);
                Send(host, ReleaseKind, LeftButton, SecondHalf);
                _ = Mouse.Capture(null);
            });

        await Assert.That(second.Count).IsEqualTo(0);
        await Assert.That(first[0]).IsEqualTo("PreviewMouseDown Left Pressed");
        await Assert.That(first[^1]).IsEqualTo("MouseUp Left Released");
        await Assert.That(outside).IsEqualTo(1);
    }

    /// <summary>Middle button presses and releases go to the captured element as well.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CapturedElementReceivesMiddleButtonWherever()
    {
        var first = new List<string>();
        var second = new List<string>();
        WithHost(
            static () => CreateColumns(),
            (host, content) =>
            {
                var panel = (Grid)content;
                Record(panel.Children[0], first);
                Record(panel.Children[1], second);
                _ = Mouse.Capture((IInputElement)panel.Children[0]);
                Send(host, PressKind, MiddleButton, SecondHalf);
                Send(host, ReleaseKind, MiddleButton, SecondHalf);
                _ = Mouse.Capture(null);
            });

        await Assert.That(second.Count).IsEqualTo(0);
        await Assert.That(first).IsEquivalentTo(
            ["PreviewMouseDown Middle Pressed", "MouseDown Middle Pressed", "PreviewMouseUp Middle Released", "MouseUp Middle Released"],
            TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Sub tree capture sends the press to the element under the pointer inside the sub tree, and to the captured element outside it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SubTreeCaptureRoutesToTheElementInsideTheSubTree()
    {
        object? inside = null;
        object? outside = null;
        Border? nested = null;
        Border? outer = null;
        WithHost(
            static () =>
            {
                var columns = CreateColumns();
                ((Border)columns.Children[0]).Child = new Border { Background = Brushes.White };
                return columns;
            },
            (host, content) =>
            {
                var panel = (Grid)content;
                var captured = (Border)panel.Children[0];
                outer = captured;
                nested = (Border)captured.Child;
                captured.PreviewMouseDown += (_, e) =>
                {
                    if (e.GetPosition(captured).X > Extent / Halves)
                    {
                        outside = e.OriginalSource;
                    }
                    else
                    {
                        inside = e.OriginalSource;
                    }
                };
                _ = Mouse.Capture(captured, CaptureMode.SubTree);
                Send(host, PressKind, RightButton);
                Send(host, ReleaseKind, RightButton);
                Send(host, PressKind, RightButton, SecondHalf);
                Send(host, ReleaseKind, RightButton, SecondHalf);
                _ = Mouse.Capture(null);
            });

        await Assert.That(inside).IsSameReferenceAs(nested);
        await Assert.That(outside).IsSameReferenceAs(outer);
    }

    /// <summary>Without capture a right press still goes to the element under the pointer.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutCaptureRightButtonGoesToTheElementUnderThePointer()
    {
        var first = new List<string>();
        var second = new List<string>();
        WithHost(
            static () => CreateColumns(),
            (host, content) =>
            {
                var panel = (Grid)content;
                Record(panel.Children[0], first);
                Record(panel.Children[1], second);
                Send(host, PressKind, RightButton, SecondHalf);
                Send(host, ReleaseKind, RightButton, SecondHalf);
            });

        await Assert.That(first.Count).IsEqualTo(0);
        await Assert.That(second.Count).IsEqualTo(RightClickEvents);
    }

    /// <summary>A release reaches the mouse device when the captured element was disabled meanwhile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReleaseStillReachesTheDeviceWhenTheCapturedElementIsDisabled()
    {
        var state = MouseButtonState.Pressed;
        WithHost(
            static () => CreateColumns(),
            (host, content) =>
            {
                var left = (Border)((Grid)content).Children[0];
                _ = Mouse.Capture(left);
                Send(host, PressKind, RightButton, SecondHalf);
                left.IsEnabled = false;
                Send(host, ReleaseKind, RightButton, SecondHalf);
                state = Mouse.RightButton;
                _ = Mouse.Capture(null);
            });

        await Assert.That(state).IsEqualTo(MouseButtonState.Released);
    }

    /// <summary>Creates two side by side elements that fill the window.</summary>
    /// <returns>The panel that holds both.</returns>
    private static Grid CreateColumns()
    {
        var panel = new Grid();
        panel.ColumnDefinitions.Add(new());
        panel.ColumnDefinitions.Add(new());
        var left = new Border { Background = Brushes.White };
        var right = new Border { Background = Brushes.White };
        Grid.SetColumn(right, 1);
        _ = panel.Children.Add(left);
        _ = panel.Children.Add(right);
        return panel;
    }
}
