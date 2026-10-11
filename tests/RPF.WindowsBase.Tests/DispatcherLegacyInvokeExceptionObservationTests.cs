// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that synchronous legacy invocations own their private task failures.</summary>
public sealed class DispatcherLegacyInvokeExceptionObservationTests
{
    /// <summary>A synchronous legacy failure is routed once without a second finalizer notification.</summary>
    /// <param name="handled">Whether the dispatcher accepts the callback failure.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task QueuedInvokeFailureDoesNotRaiseUnobservedTaskException(bool handled)
    {
        var expected = new InvalidOperationException("synchronous legacy failure");
        var unobserved = 0;
        EventHandler<UnobservedTaskExceptionEventArgs> handler = (_, args) =>
        {
            if (!args.Exception.InnerExceptions.Contains(expected))
            {
                return;
            }

            _ = Interlocked.Increment(ref unobserved);
        };
        TaskScheduler.UnobservedTaskException += handler;
        try
        {
            var result = RunFailingInvoke(expected, handled);
            DispatcherOperationLifetimeTests.CollectCallbacks();
            await Assert.That(result.Task!.IsAlive).IsFalse();
            await Assert.That(result.Routed).IsEqualTo(1);
            await Assert.That(result.Propagated).IsSameReferenceAs(handled ? null : expected);
            await Assert.That(unobserved).IsEqualTo(0);
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= handler;
        }
    }

    /// <summary>Runs a queued synchronous invocation without retaining or observing its private task.</summary>
    /// <param name="expected">The callback failure.</param>
    /// <param name="handled">Whether the dispatcher handles the failure.</param>
    /// <returns>The weak task reference, route count and propagated failure.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference? Task, int Routed, Exception? Propagated) RunFailingInvoke(Exception expected, bool handled)
    {
        var dispatcher = new Dispatcher();
        WeakReference? task = null;
        var routed = 0;
        Exception? propagated = null;
        dispatcher.Hooks.OperationPosted += (_, args) => task = new(args.Operation.Task);
        dispatcher.UnhandledException += (_, args) =>
        {
            routed++;
            args.Handled = handled;
        };
        try
        {
            _ = dispatcher.Invoke((Delegate)new Action(() => throw expected), DispatcherPriority.Normal);
        }
        catch (InvalidOperationException exception)
        {
            propagated = exception;
        }
        finally
        {
            dispatcher.InvokeShutdown();
        }

        return (task, routed, propagated);
    }
}
