// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks deferred layout of detached visual brush content.</summary>
[NotInParallel]
public sealed class VisualBrushLayoutTests
{
    /// <summary>The desired width of the detached content.</summary>
    private const double ContentWidth = 23;

    /// <summary>The desired height of the detached content.</summary>
    private const double ContentHeight = 31;

    /// <summary>The bounded owner-thread completion deadline.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>Checks deferred infinite measurement and desired-size arrangement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssignmentDefersLayoutUntilDispatcherPump()
    {
        var result = await OnOwner(static () =>
        {
            var source = new LayoutElement();
            var brush = new VisualBrush(source);
            var before = source.MeasureCount;
            Dispatcher.CurrentDispatcher.Pump();
            var measured = source.MeasureCount;
            var arranged = source.ArrangeCount;
            var constraint = source.Constraint;
            var size = source.RenderSize;
            Dispatcher.CurrentDispatcher.Pump();
            GC.KeepAlive(brush);
            return (before, measured, arranged, constraint, size, After: source.ArrangeCount);
        });
        await Assert.That(result.before).IsEqualTo(0);
        await Assert.That(result.measured).IsEqualTo(1);
        await Assert.That(result.arranged).IsEqualTo(1);
        await Assert.That(result.constraint).IsEqualTo(new(double.PositiveInfinity, double.PositiveInfinity));
        await Assert.That(result.size).IsEqualTo(new(ContentWidth, ContentHeight));
        await Assert.That(result.After).IsEqualTo(1);
    }

    /// <summary>Checks disabling cancels work and reenabling requests layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutoLayoutToggleCancelsAndReschedules()
    {
        var result = await OnOwner(static () =>
        {
            var source = new LayoutElement();
            var brush = new VisualBrush(source) { AutoLayoutContent = false };
            Dispatcher.CurrentDispatcher.Pump();
            var disabled = source.MeasureCount;
            brush.AutoLayoutContent = true;
            Dispatcher.CurrentDispatcher.Pump();
            return (disabled, source.MeasureCount, source.ArrangeCount);
        });
        await Assert.That(result.disabled).IsEqualTo(0);
        await Assert.That(result.MeasureCount).IsEqualTo(1);
        await Assert.That(result.ArrangeCount).IsEqualTo(1);
    }

    /// <summary>Checks replacement and clearing discard obsolete pending sources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementAndNullCancelPendingSources()
    {
        var result = await OnOwner(static () =>
        {
            var original = new LayoutElement();
            var replacement = new LayoutElement();
            var cleared = new LayoutElement();
            var brush = new VisualBrush(original) { Visual = replacement };
            var empty = new VisualBrush(cleared) { Visual = null };
            Dispatcher.CurrentDispatcher.Pump();
            GC.KeepAlive(brush);
            GC.KeepAlive(empty);
            return (Original: original.MeasureCount, Replacement: replacement.ArrangeCount, Cleared: cleared.MeasureCount);
        });
        await Assert.That(result.Original).IsEqualTo(0);
        await Assert.That(result.Replacement).IsEqualTo(1);
        await Assert.That(result.Cleared).IsEqualTo(0);
    }

    /// <summary>Checks a source attached before execution remains under parent layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachmentBeforePumpSkipsDetachedLayout()
    {
        var result = await OnOwner(static () =>
        {
            var source = new LayoutElement();
            var brush = new VisualBrush(source);
            var parent = new LayoutElement();
            parent.Add(source);
            Dispatcher.CurrentDispatcher.Pump();
            GC.KeepAlive(brush);
            return (source.MeasureCount, source.ArrangeCount);
        });
        await Assert.That(result.MeasureCount).IsEqualTo(0);
        await Assert.That(result.ArrangeCount).IsEqualTo(0);
    }

    /// <summary>Checks attachment during measurement prevents stale arrangement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachmentDuringMeasureSkipsArrangement()
    {
        var result = await OnOwner(static () =>
        {
            var parent = new LayoutElement();
            var source = new LayoutElement();
            source.Measuring = () => parent.Add(source);
            var brush = new VisualBrush(source);
            Dispatcher.CurrentDispatcher.Pump();
            GC.KeepAlive(brush);
            return (source.MeasureCount, source.ArrangeCount);
        });
        await Assert.That(result.MeasureCount).IsEqualTo(1);
        await Assert.That(result.ArrangeCount).IsEqualTo(0);
    }

    /// <summary>Checks replacement during measurement prevents stale arrangement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementDuringMeasureSkipsOriginalArrangement()
    {
        var result = await OnOwner(static () =>
        {
            var source = new LayoutElement();
            var replacement = new LayoutElement();
            var brush = new VisualBrush(source);
            source.Measuring = () => brush.Visual = replacement;
            Dispatcher.CurrentDispatcher.Pump();
            Dispatcher.CurrentDispatcher.Pump();
            return (Original: source.ArrangeCount, Replacement: replacement.ArrangeCount);
        });
        await Assert.That(result.Original).IsEqualTo(0);
        await Assert.That(result.Replacement).IsEqualTo(1);
    }

    /// <summary>Checks completed ordinary layout flushes pending brush layout once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RootArrangementFlushesPendingBrushBeforePump()
    {
        var result = await OnOwner(static () =>
        {
            var source = new LayoutElement();
            var brush = new VisualBrush(source);
            var root = new LayoutElement();
            root.Measure(new(ContentWidth, ContentHeight));
            root.Arrange(new(0, 0, ContentWidth, ContentHeight));
            var beforePump = source.ArrangeCount;
            Dispatcher.CurrentDispatcher.Pump();
            GC.KeepAlive(brush);
            return (beforePump, source.MeasureCount, source.ArrangeCount);
        });
        await Assert.That(result.beforePump).IsEqualTo(1);
        await Assert.That(result.MeasureCount).IsEqualTo(1);
        await Assert.That(result.ArrangeCount).IsEqualTo(1);
    }

    /// <summary>Checks dispatcher shutdown discards pending detached layout.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShutdownCancelsPendingLayout()
    {
        var result = await OnOwner(static () =>
        {
            var source = new LayoutElement();
            var brush = new VisualBrush(source);
            Dispatcher.CurrentDispatcher.InvokeShutdown();
            GC.KeepAlive(brush);
            return (source.MeasureCount, source.ArrangeCount);
        });
        await Assert.That(result.MeasureCount).IsEqualTo(0);
        await Assert.That(result.ArrangeCount).IsEqualTo(0);
    }

    /// <summary>Checks dispatcher publication cannot restore an obsolete pending request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReplacementInsidePostingHookRetiresOriginalRequest()
    {
        var result = await OnOwner(static () =>
        {
            var source = new LayoutElement();
            var replacement = new LayoutElement();
            var brush = new VisualBrush();
            var changed = false;
            Dispatcher.CurrentDispatcher.Hooks.OperationPosted += (_, _) =>
            {
                if (changed)
                {
                    return;
                }

                changed = true;
                brush.Visual = replacement;
            };
            brush.Visual = source;
            Dispatcher.CurrentDispatcher.Pump();
            return (Original: source.MeasureCount, Replacement: replacement.ArrangeCount);
        });
        await Assert.That(result.Original).IsEqualTo(0);
        await Assert.That(result.Replacement).IsEqualTo(1);
    }

    /// <summary>Checks a failed arrangement does not corrupt completion nesting or flush early.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ArrangementFailurePreservesPendingLayoutForNextSuccessfulPass()
    {
        var result = await OnOwner(static () =>
        {
            var source = new LayoutElement();
            var brush = new VisualBrush(source);
            var root = new LayoutElement { Arranging = static () => throw new InvalidOperationException("Arrangement failed.") };
            var failed = false;
            try
            {
                root.Arrange(new(0, 0, ContentWidth, ContentHeight));
            }
            catch (InvalidOperationException)
            {
                failed = true;
            }

            var before = source.ArrangeCount;
            root.Arranging = null;
            root.Arrange(new(0, 0, ContentWidth, ContentHeight));
            var after = source.ArrangeCount;
            Dispatcher.CurrentDispatcher.Pump();
            GC.KeepAlive(brush);
            return (failed, before, after, Final: source.ArrangeCount);
        });
        await Assert.That(result.failed).IsTrue();
        await Assert.That(result.before).IsEqualTo(0);
        await Assert.That(result.after).IsEqualTo(1);
        await Assert.That(result.Final).IsEqualTo(1);
    }

    /// <summary>Runs all layout operations synchronously on an isolated dispatcher owner.</summary>
    /// <typeparam name="T">The observed result type.</typeparam>
    /// <param name="action">The synchronous owner-thread scenario.</param>
    /// <returns>The observations after dispatcher cleanup.</returns>
    private static Task<T> OnOwner<T>(Func<T> action)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                T result;
                try
                {
                    result = action();
                }
                finally
                {
                    Dispatcher.CurrentDispatcher.InvokeShutdown();
                }

                completion.SetResult(result);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        return completion.Task.WaitAsync(TimeSpan.FromSeconds(TimeoutSeconds));
    }

    /// <summary>Records the layout callbacks and permits measurement-time mutations.</summary>
    private sealed class LayoutElement : UIElement
    {
        /// <summary>Gets the number of measurements.</summary>
        public int MeasureCount { get; private set; }

        /// <summary>Gets the number of arrangements.</summary>
        public int ArrangeCount { get; private set; }

        /// <summary>Gets the last measurement constraint.</summary>
        public Size Constraint { get; private set; }

        /// <summary>Gets or sets the measurement callback.</summary>
        public Action? Measuring { get; set; }

        /// <summary>Gets or sets the arrangement callback.</summary>
        public Action? Arranging { get; set; }

        /// <summary>Attaches a child without arranging it.</summary>
        /// <param name="child">The child to attach.</param>
        public void Add(LayoutElement child) => AttachVisual(child);

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            MeasureCount++;
            Constraint = availableSize;
            Measuring?.Invoke();
            return new(ContentWidth, ContentHeight);
        }

        /// <inheritdoc/>
        protected override void ArrangeCore(Size finalSize)
        {
            ArrangeCount++;
            Arranging?.Invoke();
        }
    }
}
