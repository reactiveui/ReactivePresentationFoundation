// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Checks the lifetime of queue-owned layout failures.</summary>
public sealed partial class UIElementLayoutFailureTests
{
    /// <summary>A handled layout failure remains faulted but does not later raise an unobserved task exception.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QueuedLayoutFailureIsRoutedAndObserved()
    {
        var expected = new InvalidOperationException("queued layout failure");
        var completion = new TaskCompletionSource<(Task Task, int Routed, DispatcherPriority Priority)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(RunFailingQueuedLayout(expected));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        if (OperatingSystem.IsWindows())
        {
            thread.SetApartmentState(ApartmentState.STA);
        }

        thread.Start();
        var result = await completion.Task;
        var observed = TaskFailureObservation.IsObserved(result.Task);
        var failure = result.Task.Exception?.InnerException;
        await Assert.That(result.Task.IsFaulted).IsTrue();
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(observed).IsTrue();
        await Assert.That(result.Routed).IsEqualTo(1);
        await Assert.That(result.Priority).IsEqualTo(DispatcherPriority.Render);
    }

    /// <summary>Runs a failing posted layout without consuming its task exception.</summary>
    /// <param name="expected">The application callback failure.</param>
    /// <returns>The task, routing count and posted priority.</returns>
    private static (Task Task, int Routed, DispatcherPriority Priority) RunFailingQueuedLayout(Exception expected)
    {
        const int RootWidth = 100;
        const int RootHeight = 80;
        var dispatcher = Dispatcher.CurrentDispatcher;
        var leaf = new FaultingLayoutElement(expected);
        var root = new Border { Child = leaf };
        root.Measure(new(RootWidth, RootHeight));
        root.Arrange(new(0, 0, RootWidth, RootHeight));
        DispatcherOperation? operation = null;
        DispatcherHookEventHandler posted = (_, args) => operation = args.Operation;
        var routed = 0;
        dispatcher.UnhandledException += (_, args) =>
        {
            if (!ReferenceEquals(args.Exception, expected))
            {
                return;
            }

            routed++;
            leaf.Fail = false;
            args.Handled = true;
        };
        dispatcher.Hooks.OperationPosted += posted;
        leaf.Fail = true;
        leaf.InvalidateMeasure();
        dispatcher.Hooks.OperationPosted -= posted;
        var frame = new DispatcherFrame();
        _ = dispatcher.BeginInvoke(() => frame.Continue = false, DispatcherPriority.SystemIdle);
        Dispatcher.PushFrame(frame);
        var task = operation!.Task;
        var result = (task, routed, operation.Priority);
        dispatcher.InvokeShutdown();
        return result;
    }

    /// <summary>Throws a supplied failure from a queued measurement until the handler clears it.</summary>
    /// <param name="failure">The failure routed by the dispatcher.</param>
    private sealed class FaultingLayoutElement(Exception failure) : FrameworkElement
    {
        /// <summary>Gets or sets whether measurement should fail.</summary>
        internal bool Fail { get; set; }

        /// <inheritdoc/>
        protected override Size MeasureOverride(Size availableSize)
        {
            const int DesiredWidth = 20;
            const int DesiredHeight = 10;
            if (Fail)
            {
                throw failure;
            }

            return new(DesiredWidth, DesiredHeight);
        }
    }
}
