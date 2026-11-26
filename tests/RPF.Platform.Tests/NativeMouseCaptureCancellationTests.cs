// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Tests;

/// <summary>Checks explicit mouse capture retirement when a native window loses input.</summary>
[NotInParallel]
public sealed class NativeMouseCaptureCancellationTests
{
    /// <summary>The input operation that starts a replacement gesture.</summary>
    private const int ReplacementGesture = 2;

    /// <summary>The input operation that moves focus.</summary>
    private const int ReplacementFocus = 3;

    /// <summary>Native cancellation releases capture even without an implicit gesture.</summary>
    /// <param name="deactivate">Whether the window deactivates.</param>
    /// <param name="pressed">Whether an implicit gesture is active.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task CancellationReleasesExplicitCapture(bool deactivate, bool pressed)
    {
        var target = new Border { Focusable = true };
        var input = Arrange(target);
        var lost = 0;
        var captureClearedDuringLost = false;
        target.LostMouseCapture += (_, _) =>
        {
            lost++;
            captureClearedDuringLost = Mouse.Captured is null && !target.IsMouseCaptured;
        };
        try
        {
            if (pressed)
            {
                input.PointerPressed(new(1, 1));
            }

            _ = target.CaptureMouse();
            Cancel(input, deactivate);
            Cancel(input, deactivate);
            await Assert.That(Mouse.Captured).IsNull();
            await Assert.That(target.IsMouseCaptured).IsFalse();
            await Assert.That(lost).IsEqualTo(1);
            await Assert.That(captureClearedDuringLost).IsTrue();
        }
        finally
        {
            _ = Mouse.Capture(null);
            input.Deactivate();
        }
    }

    /// <summary>Cancellation from another window does not release its capture.</summary>
    /// <param name="deactivate">Whether the window deactivates.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CancellationPreservesOtherWindowCapture(bool deactivate)
    {
        var target = new Border();
        var ownerInput = Arrange(target);
        var otherInput = Arrange(new Border());
        var lost = 0;
        target.LostMouseCapture += (_, _) => lost++;
        try
        {
            _ = target.CaptureMouse();
            Cancel(otherInput, deactivate);
            await Assert.That(Mouse.Captured).IsSameReferenceAs(target);
            await Assert.That(lost).IsEqualTo(0);
        }
        finally
        {
            _ = Mouse.Capture(null);
            ownerInput.Deactivate();
        }
    }

    /// <summary>A lost-capture handler can start a replacement gesture without its cancellation.</summary>
    /// <param name="deactivate">Whether the window deactivates.</param>
    /// <param name="fail">Whether the capture callback fails after starting the new gesture.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task LostCapturePreservesReentrantGesture(bool deactivate, bool fail)
    {
        var target = new Button();
        var input = Arrange(target);
        var clicks = 0;
        target.Click += (_, _) => clicks++;
        input.PointerPressed(new(1, 1));
        _ = target.CaptureMouse();
        var expected = new InvalidOperationException("Replacement capture callback failed.");
        MouseEventHandler restart = (_, _) =>
        {
            input.PointerPressed(new(1, 1));
            _ = target.CaptureMouse();
            if (!fail)
            {
                return;
            }

            throw expected;
        };
        target.LostMouseCapture += restart;
        try
        {
            Exception? actual = null;
            try
            {
                Cancel(input, deactivate);
            }
            catch (InvalidOperationException exception)
            {
                actual = exception;
            }

            await Assert.That(actual).IsSameReferenceAs(fail ? expected : null);
            await Assert.That(Mouse.Captured).IsSameReferenceAs(target);
            await Assert.That(target.IsPressed).IsTrue();
            input.PointerReleased(new(1, 1));
            await Assert.That(clicks).IsEqualTo(1);
        }
        finally
        {
            target.LostMouseCapture -= restart;
            _ = Mouse.Capture(null);
            input.Deactivate();
        }
    }

    /// <summary>Reentrant motion, exit, and a different target do not leave the original gesture active.</summary>
    /// <param name="deactivate">Whether the window deactivates.</param>
    /// <param name="thumb">Whether to test a thumb instead of a button.</param>
    /// <param name="operation">The reentrant input operation.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false, 0)]
    [Arguments(false, false, 1)]
    [Arguments(false, false, 2)]
    [Arguments(false, false, 3)]
    [Arguments(false, true, 0)]
    [Arguments(false, true, 1)]
    [Arguments(false, true, 2)]
    [Arguments(false, true, 3)]
    [Arguments(true, false, 0)]
    [Arguments(true, false, 1)]
    [Arguments(true, false, 2)]
    [Arguments(true, false, 3)]
    [Arguments(true, true, 0)]
    [Arguments(true, true, 1)]
    [Arguments(true, true, 2)]
    [Arguments(true, true, 3)]
    public async Task ReentrantInputStillCancelsOriginalGesture(bool deactivate, bool thumb, int operation)
    {
        UIElement original = thumb ? new System.Windows.Controls.Primitives.Thumb { Focusable = true } : new Button();
        var replacement = new Button();
        var root = new Grid();
        root.ColumnDefinitions.Add(new());
        root.ColumnDefinitions.Add(new());
        Grid.SetColumn(replacement, 1);
        _ = root.Children.Add(original);
        _ = root.Children.Add(replacement);
        const double Extent = 40;
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        var input = new WindowInputDispatcher(root);
        input.PointerPressed(new(1, 1));
        _ = original.CaptureMouse();
        MouseEventHandler reenter = (_, _) => Reenter(input, replacement, operation, Extent);
        original.LostMouseCapture += reenter;
        try
        {
            Cancel(input, deactivate);
            var active = original is Button button ? button.IsPressed : ((System.Windows.Controls.Primitives.Thumb)original).IsDragging;
            await Assert.That(active).IsFalse();
            await Assert.That(replacement.IsPressed).IsEqualTo(operation == ReplacementGesture);
            if (deactivate && operation < ReplacementGesture)
            {
                await Assert.That(Keyboard.FocusedElement).IsNull();
            }

            if (operation == ReplacementFocus)
            {
                await Assert.That(Keyboard.FocusedElement).IsSameReferenceAs(replacement);
            }
        }
        finally
        {
            original.LostMouseCapture -= reenter;
            _ = Mouse.Capture(null);
            input.Deactivate();
        }
    }

    /// <summary>A failing lost-capture callback still retires the original control gesture.</summary>
    /// <param name="deactivate">Whether the window deactivates.</param>
    /// <param name="thumb">Whether to test a thumb instead of a button.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task LostCaptureFailureStillCancelsOriginalGesture(bool deactivate, bool thumb)
    {
        UIElement original = thumb ? new System.Windows.Controls.Primitives.Thumb() : new Button();
        var input = Arrange(original);
        var expected = new InvalidOperationException("Lost capture callback failed.");
        MouseEventHandler fail = (_, _) => throw expected;
        input.PointerPressed(new(1, 1));
        _ = original.CaptureMouse();
        original.LostMouseCapture += fail;
        try
        {
            Exception? actual = null;
            try
            {
                Cancel(input, deactivate);
            }
            catch (InvalidOperationException exception)
            {
                actual = exception;
            }

            var active = original is Button button ? button.IsPressed : ((System.Windows.Controls.Primitives.Thumb)original).IsDragging;
            await Assert.That(actual).IsSameReferenceAs(expected);
            await Assert.That(active).IsFalse();
            await Assert.That(Mouse.Captured).IsNull();
            await Assert.That(Mouse.DirectlyOver).IsNull();
            await Assert.That(original.IsMouseOver).IsFalse();
            if (deactivate)
            {
                await Assert.That(Keyboard.FocusedElement).IsNull();
            }
        }
        finally
        {
            original.LostMouseCapture -= fail;
            _ = Mouse.Capture(null);
            input.Deactivate();
        }
    }

    /// <summary>Both callback failures remain observable after gesture state has been cleared.</summary>
    /// <param name="deactivate">Whether the window deactivates.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CaptureAndCancellationFailuresArePreserved(bool deactivate)
    {
        var captureFailure = new InvalidOperationException("Capture failed.");
        var cancellationFailure = new InvalidOperationException("Cancellation failed.");
        var original = new FailingCancellationButton { Failure = cancellationFailure };
        var input = Arrange(original);
        input.PointerPressed(new(1, 1));
        _ = original.CaptureMouse();
        MouseEventHandler fail = (_, _) => throw captureFailure;
        original.LostMouseCapture += fail;
        try
        {
            AggregateException? actual = null;
            try
            {
                Cancel(input, deactivate);
            }
            catch (AggregateException exception)
            {
                actual = exception;
            }

            await Assert.That(actual).IsNotNull();
            await Assert.That(actual!.InnerExceptions).IsEquivalentTo(new Exception[] { captureFailure, cancellationFailure }, TUnit.Assertions.Enums.CollectionOrdering.Matching);
            await Assert.That(original.IsPressed).IsFalse();
            await Assert.That(Mouse.Captured).IsNull();
        }
        finally
        {
            original.LostMouseCapture -= fail;
            _ = Mouse.Capture(null);
            input.Deactivate();
        }
    }

    /// <summary>Detached gesture capture is retired while capture reparented to another root survives.</summary>
    /// <param name="deactivate">Whether the window deactivates.</param>
    /// <param name="reparent">Whether the target moves to another window root.</param>
    /// <param name="container">Whether a containing panel is removed with the captured child.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, true, false)]
    [Arguments(true, false, false)]
    [Arguments(true, true, false)]
    [Arguments(false, false, true)]
    [Arguments(false, true, true)]
    [Arguments(true, false, true)]
    [Arguments(true, true, true)]
    public async Task CancellationRespectsDetachedAndReparentedCapture(bool deactivate, bool reparent, bool container)
    {
        var target = new Button();
        var root = new Grid();
        var other = new Grid();
        var panel = new Grid();
        _ = panel.Children.Add(target);
        UIElement removed = panel;
        if (!container)
        {
            panel.Children.Remove(target);
            removed = target;
        }

        _ = root.Children.Add(removed);
        const double Extent = 40;
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        var input = new WindowInputDispatcher(root);
        input.PointerPressed(new(1, 1));
        _ = target.CaptureMouse();
        root.Children.Remove(removed);
        if (reparent)
        {
            _ = other.Children.Add(removed);
        }

        try
        {
            Cancel(input, deactivate);
            await Assert.That(Mouse.Captured).IsSameReferenceAs(reparent ? target : null);
            await Assert.That(target.IsPressed).IsFalse();
        }
        finally
        {
            _ = Mouse.Capture(null);
            input.Deactivate();
        }
    }

    /// <summary>Dispatches input reentrantly from a lost-capture callback.</summary>
    /// <param name="input">The native dispatcher.</param>
    /// <param name="replacement">The other control.</param>
    /// <param name="operation">The requested input operation.</param>
    /// <param name="extent">The root extent.</param>
    private static void Reenter(WindowInputDispatcher input, Button replacement, int operation, double extent)
    {
        if (operation == 0)
        {
            input.PointerMoved(new(1, 1));
        }
        else if (operation == 1)
        {
            input.PointerExited();
        }
        else if (operation == ReplacementGesture)
        {
            input.PointerPressed(new(extent - 1, 1));
            _ = replacement.CaptureMouse();
        }
        else
        {
            _ = replacement.Focus();
        }
    }

    /// <summary>Creates a visual root for managed native-input dispatch.</summary>
    /// <param name="target">The child receiving input.</param>
    /// <returns>The dispatcher.</returns>
    private static WindowInputDispatcher Arrange(UIElement target)
    {
        const double Extent = 40;
        var root = new Grid();
        _ = root.Children.Add(target);
        root.Measure(new(Extent, Extent));
        root.Arrange(new(0, 0, Extent, Extent));
        return new(root);
    }

    /// <summary>Dispatches the requested native cancellation.</summary>
    /// <param name="input">The window dispatcher.</param>
    /// <param name="deactivate">Whether the window deactivates.</param>
    private static void Cancel(WindowInputDispatcher input, bool deactivate)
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

    /// <summary>Raises an application failure after ordinary cancellation clears its state.</summary>
    private sealed class FailingCancellationButton : Button
    {
        /// <summary>Gets or sets the failure reported by cancellation.</summary>
        internal Exception? Failure { get; set; }

        /// <inheritdoc />
        protected override void OnPointerCanceled()
        {
            base.OnPointerCanceled();
            if (Failure is not { } failure)
            {
                return;
            }

            throw failure;
        }
    }
}
