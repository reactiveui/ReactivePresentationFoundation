// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies routed drag notifications and pointer gesture ownership.</summary>
[NotInParallel]
public sealed class ThumbTests
{
    /// <summary>Delivers incremental deltas and one total completion through the parent route.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DragBubblesTypedNotificationsAndEndsExactlyOnce()
    {
        const double Start = 3;
        const double First = 8;
        const double Last = 12;
        const double Vertical = 5;
        var root = new Grid();
        var thumb = new Thumb();
        _ = root.Children.Add(thumb);
        var changes = new List<double>();
        DragCompletedEventArgs? completed = null;
        var completions = 0;
        root.AddHandler(Thumb.DragDeltaEvent, new DragDeltaEventHandler((_, e) => changes.Add(e.HorizontalChange)));
        thumb.DragCompleted += (_, e) =>
        {
            completed = e;
            completions++;
        };
        thumb.DispatchPointerPressed(new(Start, Vertical));
        var active = thumb.IsDragging;
        thumb.DispatchPointerMoved(new(First, Vertical));
        thumb.DispatchPointerMoved(new(Last, Vertical));
        thumb.DispatchPointerReleased(new(Last, Vertical));
        thumb.CancelDrag();
        thumb.DispatchPointerMoved(new(Start, Vertical));
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(active).IsTrue();
        await Assert.That(thumb.IsDragging).IsFalse();
        await Assert.That(changes).IsEquivalentTo(new[] { First - Start, Last - First });
        await Assert.That(completions).IsEqualTo(1);
        await Assert.That(completed!.HorizontalChange).IsEqualTo(Last - Start);
        await Assert.That(completed.Canceled).IsFalse();
    }

    /// <summary>Read-only state rejects public writes and cancellation ends before handlers run.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelResetsReadOnlyStateBeforeNotification()
    {
        var thumb = new Thumb();
        var canceled = false;
        var activeAtCompletion = true;
        thumb.DragCompleted += (_, e) =>
        {
            canceled = e.Canceled;
            activeAtCompletion = thumb.IsDragging;
        };
        thumb.DispatchPointerPressed(new());
        thumb.CancelDrag();
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(canceled).IsTrue();
        await Assert.That(activeAtCompletion).IsFalse();
        await Assert.That(() => thumb.SetValue(Thumb.IsDraggingProperty, true)).Throws<InvalidOperationException>();
    }

    /// <summary>Disabling, hiding, and detaching a thumb each cancel its active gesture.</summary>
    /// <param name="change">The lifecycle change.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("Disabled")]
    [Arguments("Hidden")]
    [Arguments("Detached")]
    public async Task LifecycleChangesCancelActiveDrag(string change)
    {
        var root = new Grid();
        var thumb = new Thumb();
        _ = root.Children.Add(thumb);
        var canceled = false;
        thumb.DragCompleted += (_, e) => canceled = e.Canceled;
        thumb.DispatchPointerPressed(new());
        Action transition = change switch
        {
            "Disabled" => () => thumb.IsEnabled = false,
            "Hidden" => () => thumb.Visibility = Visibility.Hidden,
            _ => () => _ = root.Children.Remove(thumb),
        };
        transition();

        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(canceled).IsTrue();
        await Assert.That(thumb.IsDragging).IsFalse();
    }

    /// <summary>Public gesture APIs reject access from a different thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OffThreadCancellationAndInputAreRejected()
    {
        var thumb = new Thumb();
        Exception? cancellation = null;
        Exception? input = null;
        var thread = new Thread(() =>
        {
            try
            {
                thumb.CancelDrag();
            }
            catch (InvalidOperationException error)
            {
                cancellation = error;
            }

            try
            {
                thumb.DispatchPointerPressed(new());
            }
            catch (InvalidOperationException error)
            {
                input = error;
            }
        });
        thread.Start();
        thread.Join();
        await Assert.That(cancellation).IsTypeOf<InvalidOperationException>();
        await Assert.That(input).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Canceling from a dragging-state observer does not publish a stale start notification.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StartupObserverCanDisableWithoutStartingCanceledGesture()
    {
        const int CanceledGestures = 2;
        var thumb = new Thumb();
        var starts = 0;
        var canceled = 0;
        thumb.DragStarted += (_, _) => starts++;
        thumb.DragCompleted += (_, e) => canceled += e.Canceled ? 1 : 0;
        using (thumb.ObserveValue(Thumb.IsDraggingProperty).Subscribe(new Observer<object?>(value =>
        {
            if (value is not true)
            {
                return;
            }

            thumb.IsEnabled = false;
        })))
        {
            thumb.DispatchPointerPressed(new());
        }

        var active = thumb.IsDragging;
        var canceledStarts = starts;
        thumb.IsEnabled = true;
        thumb.DispatchPointerPressed(new());
        thumb.CancelDrag();
        await Assert.That(active).IsFalse();
        await Assert.That(canceledStarts).IsEqualTo(0);
        await Assert.That(starts).IsEqualTo(1);
        await Assert.That(canceled).IsEqualTo(CanceledGestures);
    }

    /// <summary>A failing startup observer cannot strand the thumb in the dragging state.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StartupObserverFailureCancelsAndAllowsNextGesture()
    {
        const int ExpectedCompletions = 2;
        var thumb = new Thumb();
        Exception? failure = null;
        var completions = 0;
        thumb.DragCompleted += (_, _) => completions++;
        using (thumb.ObserveValue(Thumb.IsDraggingProperty).Subscribe(new Observer<object?>(static value =>
        {
            if (value is not true)
            {
                return;
            }

            throw new InvalidOperationException("Test observer rejected startup.");
        })))
        {
            try
            {
                thumb.DispatchPointerPressed(new());
            }
            catch (InvalidOperationException error)
            {
                failure = error;
            }
        }

        var activeAfterFailure = thumb.IsDragging;
        thumb.DispatchPointerPressed(new());
        var restarted = thumb.IsDragging;
        thumb.CancelDrag();
        await Assert.That(failure).IsNotNull();
        await Assert.That(activeAfterFailure).IsFalse();
        await Assert.That(restarted).IsTrue();
        await Assert.That(completions).IsEqualTo(ExpectedCompletions);
    }

    /// <summary>State callbacks cannot replace a gesture before its completion notification.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompletionObserverCannotInterleaveReplacementGesture()
    {
        const int ExpectedGestures = 2;
        var thumb = new Thumb();
        var starts = 0;
        var completions = 0;
        var allowReplacement = false;
        thumb.DragStarted += (_, _) => starts++;
        thumb.DragCompleted += (_, _) => completions++;
        using var observation = thumb.ObserveValue(Thumb.IsDraggingProperty).Subscribe(new Observer<object?>(value =>
        {
            if (value is not false || !allowReplacement)
            {
                return;
            }

            thumb.DispatchPointerPressed(new());
        }));
        thumb.DispatchPointerPressed(new());
        allowReplacement = true;
        thumb.CancelDrag();
        allowReplacement = false;
        var active = thumb.IsDragging;
        var startsAfterCancel = starts;
        thumb.DispatchPointerPressed(new());
        thumb.CancelDrag();
        await Assert.That(active).IsFalse();
        await Assert.That(startsAfterCancel).IsEqualTo(1);
        await Assert.That(starts).IsEqualTo(ExpectedGestures);
        await Assert.That(completions).IsEqualTo(ExpectedGestures);
    }

    /// <summary>Cancellation completes a failed drag without replacing its startup or delta failure.</summary>
    /// <param name="startup">Whether the first failure occurs during startup.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task DragCallbackFailureSurvivesFailingCompletionAndAllowsNextGesture(bool startup)
    {
        const int ExpectedGestures = 2;
        const double Movement = 5;
        var primary = new InvalidOperationException("Primary drag callback failed.");
        var secondary = new InvalidOperationException("Secondary completion callback failed.");
        var thumb = new Thumb();
        var failing = true;
        var starts = 0;
        var completions = 0;
        var canceled = false;
        thumb.DragStarted += (_, _) =>
        {
            starts++;
            if (!failing || !startup)
            {
                return;
            }

            throw primary;
        };
        thumb.DragDelta += (_, _) => ThrowWhen(failing && !startup, primary);
        thumb.DragCompleted += (_, args) =>
        {
            completions++;
            if (!failing)
            {
                return;
            }

            canceled = args.Canceled;
            throw secondary;
        };
        if (!startup)
        {
            thumb.DispatchPointerPressed(new());
        }

        Action failingInput = startup ? () => thumb.DispatchPointerPressed(new()) : () => thumb.DispatchPointerMoved(new(Movement, 0));
        var actual = CaptureFailure(failingInput);
        var activeAfterFailure = thumb.IsDragging;
        failing = false;
        thumb.DispatchPointerPressed(new());
        var restarted = thumb.IsDragging;
        thumb.DispatchPointerReleased(new());
        var activeAfterRelease = thumb.IsDragging;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(actual).IsSameReferenceAs(primary);
        await Assert.That(canceled).IsTrue();
        await Assert.That(activeAfterFailure).IsFalse();
        await Assert.That(restarted).IsTrue();
        await Assert.That(activeAfterRelease).IsFalse();
        await Assert.That(starts).IsEqualTo(ExpectedGestures);
        await Assert.That(completions).IsEqualTo(ExpectedGestures);
    }

    /// <summary>A failing state observer still receives completion without losing its first exception or blocking future gestures.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CompletionStateFailureSurvivesFailingEventAndAllowsNextGesture()
    {
        const int ExpectedCompletions = 2;
        var primary = new InvalidOperationException("Dragging-state observer failed.");
        var secondary = new InvalidOperationException("Completion event failed.");
        var thumb = new Thumb();
        var failing = false;
        var completions = 0;
        thumb.DragCompleted += (_, _) =>
        {
            completions++;
            if (!failing)
            {
                return;
            }

            throw secondary;
        };
        InvalidOperationException? actual;
        using (thumb.ObserveValue(Thumb.IsDraggingProperty).Subscribe(new Observer<object?>(value =>
        {
            if (!failing || value is not false)
            {
                return;
            }

            throw primary;
        })))
        {
            thumb.DispatchPointerPressed(new());
            failing = true;
            actual = CaptureFailure(thumb.CancelDrag);
        }

        var activeAfterFailure = thumb.IsDragging;
        failing = false;
        thumb.DispatchPointerPressed(new());
        var restarted = thumb.IsDragging;
        thumb.CancelDrag();
        var activeAfterCancel = thumb.IsDragging;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(actual).IsSameReferenceAs(primary);
        await Assert.That(activeAfterFailure).IsFalse();
        await Assert.That(restarted).IsTrue();
        await Assert.That(activeAfterCancel).IsFalse();
        await Assert.That(completions).IsEqualTo(ExpectedCompletions);
    }

    /// <summary>Ancestor cancellation still visits siblings when a completed child removes itself.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AncestorCancellationSurvivesChildCollectionMutation()
    {
        var grid = new Grid();
        var first = new Thumb();
        var second = new Thumb();
        _ = grid.Children.Add(first);
        _ = grid.Children.Add(second);
        var secondCanceled = false;
        first.DragCompleted += (_, _) => grid.Children.Remove(first);
        second.DragCompleted += (_, e) => secondCanceled = e.Canceled;
        first.DispatchPointerPressed(new());
        second.DispatchPointerPressed(new());
        grid.IsEnabled = false;
        var active = second.IsDragging;
        await Assert.That(secondCanceled).IsTrue();
        await Assert.That(active).IsFalse();
    }

    /// <summary>A failing completion callback does not leave a sibling gesture active.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AncestorCancellationFinishesSiblingsBeforeRethrowingFirstFailure()
    {
        var grid = new Grid();
        var first = new Thumb();
        var second = new Thumb();
        _ = grid.Children.Add(first);
        _ = grid.Children.Add(second);
        var expected = new InvalidOperationException("Completion callback failed.");
        var canceled = false;
        first.DragCompleted += (_, _) => throw expected;
        second.DragCompleted += (_, e) => canceled = e.Canceled;
        first.DispatchPointerPressed(new());
        second.DispatchPointerPressed(new());
        Exception? actual = null;
        try
        {
            grid.IsEnabled = false;
        }
        catch (InvalidOperationException exception)
        {
            actual = exception;
        }

        var firstActive = first.IsDragging;
        var secondActive = second.IsDragging;
        await Assert.That(actual).IsSameReferenceAs(expected);
        await Assert.That(canceled).IsTrue();
        await Assert.That(firstActive).IsFalse();
        await Assert.That(secondActive).IsFalse();
    }

    /// <summary>Captures callback failures on the same thread that owns the drag.</summary>
    /// <param name="operation">The operation expected to fail.</param>
    /// <returns>The original callback failure or null.</returns>
    private static InvalidOperationException? CaptureFailure(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }

    /// <summary>Throws the selected scenario failure while its callback is enabled.</summary>
    /// <param name="enabled">Whether this callback must fail.</param>
    /// <param name="exception">The scenario's original failure.</param>
    private static void ThrowWhen(bool enabled, InvalidOperationException exception)
    {
        if (!enabled)
        {
            return;
        }

        throw exception;
    }
}
