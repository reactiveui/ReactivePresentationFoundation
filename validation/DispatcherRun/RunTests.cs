// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;

namespace RPF.Validation.DispatcherRun;

/// <summary>Checks the main frame through owner-thread public behavior.</summary>
[SuppressMessage("StyleSharp", "SST1471", Justification = "Literal bounds and expected callback counts make these public behavior checks explicit.")]
public sealed class RunTests
{
    /// <summary>Checks queued execution, owner identity and clean exit followed by reentry.</summary>
    [Test]
    public void QueuedExecutionAndReentry() => RunOwner(static () =>
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var count = 0;
        RunCaller.Execute(() =>
        {
            Check(dispatcher.CheckAccess(), "The queued callback runs on its dispatcher owner.");
            ++count;
        });
        RunCaller.Execute(() => ++count);
        Check(count == 2, "A new main frame runs after ExitAllFrames was reset.");
    });

    /// <summary>Checks nested main frames both honor the same exit request and unwind.</summary>
    [Test]
    public void NestedRunExitsAndReenters() => RunOwner(static () =>
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        var nestedReturned = false;
        _ = dispatcher.BeginInvoke(() =>
        {
            _ = dispatcher.BeginInvoke(Dispatcher.ExitAllFrames);
            Dispatcher.Run();
            nestedReturned = true;
        });
        Dispatcher.Run();
        Check(nestedReturned, "Nested and outer Run both exit.");
        RunCaller.Execute(static () => { });
    });

    /// <summary>Checks shutdown ends the default frame and prevents subsequent entry.</summary>
    [Test]
    public void ShutdownStopsMainFrame() => RunOwner(static () =>
    {
        var dispatcher = Dispatcher.CurrentDispatcher;
        _ = dispatcher.BeginInvoke(dispatcher.InvokeShutdown);
        Dispatcher.Run();
        Check(dispatcher.HasShutdownStarted && dispatcher.HasShutdownFinished, "Shutdown completes before Run returns.");
        ExpectInvalidOperation(Dispatcher.Run);
    });

    /// <summary>Checks processing suppression rejects Run without consuming queued work.</summary>
    [Test]
    public void DisabledProcessingRejectsEntry() => RunOwner(static () =>
    {
        var ran = false;
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(() =>
        {
            ran = true;
            Dispatcher.ExitAllFrames();
        });
        using (Dispatcher.CurrentDispatcher.DisableProcessing())
        {
            ExpectInvalidOperation(Dispatcher.Run);
            Check(!ran, "Disabled Run does not execute queued work.");
        }

        Dispatcher.Run();
        Check(ran, "Disposal restores main frame processing.");
    });

    /// <summary>Checks an unhandled callback propagates and the frame can subsequently run again.</summary>
    [Test]
    public void CallbackFailureUnwindsFrame() => RunOwner(static () =>
    {
        var expected = new InvalidOperationException("run callback failure");
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(() => throw expected);
        try
        {
            Dispatcher.Run();
            throw new InvalidOperationException("Run swallowed an unhandled failure.");
        }
        catch (InvalidOperationException actual) when (ReferenceEquals(actual, expected))
        {
        }

        RunCaller.Execute(static () => { });
    });

    /// <summary>Checks the public handled exception route permits continued frame processing.</summary>
    [Test]
    public void HandledCallbackFailureContinues() => RunOwner(static () =>
    {
        var handled = false;
        var dispatcher = Dispatcher.CurrentDispatcher;
        dispatcher.UnhandledException += (_, args) =>
        {
            handled = true;
            args.Handled = true;
        };
        _ = dispatcher.BeginInvoke(static () => throw new InvalidOperationException("handled"));
        RunCaller.Execute(() => Check(handled, "The handled callback failure precedes later work."));
    });

    /// <summary>Checks foreign queued work wakes a waiting main frame.</summary>
    [Test]
    public void ForeignQueueWakesIdleRun()
    {
        using var entered = new ManualResetEventSlim();
        Dispatcher? dispatcher = null;
        var ran = false;
        var producer = new Thread(() =>
        {
            if (!entered.Wait(TimeSpan.FromSeconds(10)))
            {
                return;
            }

            _ = dispatcher!.BeginInvoke(() =>
            {
                ran = true;
                Dispatcher.ExitAllFrames();
            });
        }) { IsBackground = true };
        producer.Start();
        RunOwner(() =>
        {
            dispatcher = Dispatcher.CurrentDispatcher;
            entered.Set();
            Dispatcher.Run();
            Check(ran, "Foreign queued work executes before the main frame returns.");
        });
        Check(producer.Join(TimeSpan.FromSeconds(10)), "The producer terminates.");
    }

    /// <summary>Requires the processing or shutdown guard to reject entry.</summary>
    /// <param name="action">The guarded action.</param>
    private static void ExpectInvalidOperation(Action action)
    {
        try
        {
            action();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException("Run did not reject guarded entry.");
    }

    /// <summary>Runs a case on a fresh bounded background owner.</summary>
    /// <param name="action">The owner-thread case.</param>
    private static void RunOwner(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        thread.Start();
        Check(thread.Join(TimeSpan.FromSeconds(10)), "The main frame returns within the owner bound.");
        if (failure is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Requires a public observation.</summary>
    /// <param name="condition">The observed state.</param>
    /// <param name="message">The failed assertion.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }
}
