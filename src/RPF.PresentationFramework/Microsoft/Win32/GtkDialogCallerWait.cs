// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;
using RPF.Presentation;

namespace Microsoft.Win32;

/// <summary>Waits on the calling dispatcher for an operation running on another thread.</summary>
internal static class GtkDialogCallerWait
{
    /// <summary>Pumps the caller until completion, cancellation or dispatcher shutdown.</summary>
    /// <param name="operation">The operation whose completion ends the frame.</param>
    /// <param name="cancellationToken">A signal to stop waiting without claiming the operation has completed.</param>
    /// <returns>Whether the operation has completed when the method returns.</returns>
    /// <remarks>
    /// A false result does not imply the operation has stopped. Its owner must cancel and join it before releasing
    /// resources used by the operation. The caller reads the result or exception from the completed task itself.
    /// </remarks>
    internal static bool Wait(Task operation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);
        var dispatcher = Dispatcher.CurrentDispatcher;
        var frame = new DispatcherFrame(exitWhenRequested: false);
        var completion = new Completion(frame);
        EventHandler stopOnShutdown = (_, _) => frame.Continue = false;
        dispatcher.ShutdownStarted += stopOnShutdown;
        using var registration = cancellationToken.UnsafeRegister(static state => ((DispatcherFrame)state!).Continue = false, frame);
        _ = operation.ContinueWith(
            static (_, state) => ((Completion)state!).Stop(),
            completion,
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
        try
        {
            if (!operation.IsCompleted && !PresentationRuntime.IsDispatcherStopping && frame.Continue)
            {
                Dispatcher.PushFrame(frame);
            }

            return operation.IsCompleted;
        }
        finally
        {
            completion.Detach();
            dispatcher.ShutdownStarted -= stopOnShutdown;
        }
    }

    /// <summary>A detachable frame reference prevents a pending task from retaining a departed dispatcher.</summary>
    /// <param name="frame">The frame to stop on completion.</param>
    private sealed class Completion(DispatcherFrame frame)
    {
        /// <summary>The frame while the caller is waiting.</summary>
        private DispatcherFrame? _frame = frame;

        /// <summary>Detaches the frame after the caller has stopped waiting.</summary>
        internal void Detach() => _ = Interlocked.Exchange(ref _frame, null);

        /// <summary>Stops the frame if the caller is still waiting.</summary>
        internal void Stop()
        {
            var active = Interlocked.Exchange(ref _frame, null);
            if (active is null)
            {
                return;
            }

            active.Continue = false;
        }
    }
}
