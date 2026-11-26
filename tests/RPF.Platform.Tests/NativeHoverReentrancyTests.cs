// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks that native hover transitions preserve input dispatched by application callbacks.</summary>
[NotInParallel]
public sealed class NativeHoverReentrancyTests
{
    /// <summary>The root extent.</summary>
    private const double Extent = 40;

    /// <summary>A native exit callback can move the pointer onto another control.</summary>
    /// <param name="operation">The native hover cleanup operation.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    public async Task ExitCallbackPreservesReplacementHover(int operation)
    {
        var first = new HoverProbe { Focusable = true };
        var second = new Border { Focusable = true };
        var input = Arrange(first, second);
        input.PointerMoved(new(1, 1));
        first.Exited = () => input.PointerMoved(new(Extent - 1, 1));
        try
        {
            if (operation == 0)
            {
                input.PointerExited();
            }
            else if (operation == 1)
            {
                input.PointerCanceled();
            }
            else
            {
                input.Deactivate();
            }

            await Assert.That(Mouse.DirectlyOver).IsSameReferenceAs(second);
            await Assert.That(first.IsMouseOver).IsFalse();
            await Assert.That(second.IsMouseOver).IsTrue();
        }
        finally
        {
            first.Exited = null;
            input.Deactivate();
        }
    }

    /// <summary>An entry callback's new pointer position survives the abandoned outer move.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task EntryCallbackPreservesReplacementHover()
    {
        var first = new HoverProbe { Focusable = true };
        var second = new Border { Focusable = true };
        var input = Arrange(first, second);
        first.Entered = () => input.PointerMoved(new(Extent - 1, 1));
        try
        {
            input.PointerMoved(new(1, 1));
            await Assert.That(Mouse.DirectlyOver).IsSameReferenceAs(second);
            await Assert.That(first.IsMouseOver).IsFalse();
            await Assert.That(second.IsMouseOver).IsTrue();
        }
        finally
        {
            first.Entered = null;
            input.Deactivate();
        }
    }

    /// <summary>A lost-capture callback's motion survives cancellation even if that callback fails.</summary>
    /// <param name="deactivate">Whether to deactivate the window.</param>
    /// <param name="fail">Whether the callback fails after moving.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task LostCaptureMotionPreservesReplacementHover(bool deactivate, bool fail)
    {
        var first = new HoverProbe { Focusable = true };
        var second = new Border { Focusable = true };
        var input = Arrange(first, second);
        input.PointerPressed(new(1, 1));
        _ = first.CaptureMouse();
        var expected = new InvalidOperationException("Capture callback failed after motion.");
        MouseEventHandler move = (_, _) =>
        {
            input.PointerMoved(new(Extent - 1, 1));
            if (!fail)
            {
                return;
            }

            throw expected;
        };
        first.LostMouseCapture += move;
        try
        {
            Exception? actual = null;
            try
            {
                if (deactivate)
                {
                    input.Deactivate();
                }
                else
                {
                    input.PointerCanceled();
                }
            }
            catch (InvalidOperationException exception)
            {
                actual = exception;
            }

            await Assert.That(actual).IsSameReferenceAs(fail ? expected : null);
            await Assert.That(Mouse.DirectlyOver).IsSameReferenceAs(second);
            await Assert.That(second.IsMouseOver).IsTrue();
        }
        finally
        {
            first.LostMouseCapture -= move;
            input.Deactivate();
        }
    }

    /// <summary>Nested movement to the pending target enters it exactly once.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task ExitCallbackEntersPendingTargetExactlyOnce()
    {
        var first = new HoverProbe { Focusable = true };
        var second = new HoverProbe { Focusable = true };
        var input = Arrange(first, second);
        var entries = 0;
        second.Entered = () => entries++;
        input.PointerMoved(new(1, 1));
        first.Exited = () => input.PointerMoved(new(Extent - 1, 1));
        try
        {
            input.PointerMoved(new(Extent - 1, 1));
            await Assert.That(entries).IsEqualTo(1);
            await Assert.That(Mouse.DirectlyOver).IsSameReferenceAs(second);
        }
        finally
        {
            first.Exited = null;
            input.Deactivate();
        }
    }

    /// <summary>Capture and exit failures remain visible while hover and focus are cleared.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task CaptureAndExitFailuresStillClearDeactivatedState()
    {
        var first = new HoverProbe { Focusable = true };
        var second = new Border();
        var input = Arrange(first, second);
        input.PointerPressed(new(1, 1));
        _ = first.CaptureMouse();
        var captureFailure = new InvalidOperationException("Capture callback failed.");
        var exitFailure = new InvalidOperationException("Exit callback failed.");
        MouseEventHandler fail = (_, _) => throw captureFailure;
        first.LostMouseCapture += fail;
        first.Exited = () => throw exitFailure;
        try
        {
            AggregateException? actual = null;
            try
            {
                input.Deactivate();
            }
            catch (AggregateException exception)
            {
                actual = exception;
            }

            await Assert.That(actual).IsNotNull();
            await Assert.That(actual!.InnerExceptions).IsEquivalentTo(new Exception[] { captureFailure, exitFailure }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(Mouse.Captured).IsNull();
            await Assert.That(Mouse.DirectlyOver).IsNull();
            await Assert.That(first.IsMouseOver).IsFalse();
            await Assert.That(Keyboard.FocusedElement).IsNull();
        }
        finally
        {
            first.LostMouseCapture -= fail;
            first.Exited = null;
            input.Deactivate();
        }
    }

    /// <summary>Arranges two side-by-side controls.</summary>
    /// <param name="first">The control with application callbacks.</param>
    /// <param name="second">The replacement hover target.</param>
    /// <returns>The native dispatcher.</returns>
    private static WindowInputDispatcher Arrange(UIElement first, UIElement second)
    {
        var root = new Grid();
        root.ColumnDefinitions.Add(new());
        root.ColumnDefinitions.Add(new());
        Grid.SetColumn(second, 1);
        _ = root.Children.Add(first);
        _ = root.Children.Add(second);
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        return new(root);
    }

    /// <summary>Provides application callbacks during native pointer hover transitions.</summary>
    private sealed class HoverProbe : Border
    {
        /// <summary>Gets or sets the entry callback.</summary>
        internal Action? Entered { get; set; }

        /// <summary>Gets or sets the exit callback.</summary>
        internal Action? Exited { get; set; }

        /// <inheritdoc />
        protected override void OnPointerEntered(Point position)
        {
            base.OnPointerEntered(position);
            Entered?.Invoke();
        }

        /// <inheritdoc />
        protected override void OnPointerExited(Point position)
        {
            base.OnPointerExited(position);
            Exited?.Invoke();
        }
    }
}
