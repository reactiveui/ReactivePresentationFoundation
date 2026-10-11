// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.ExceptionServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises explicit frame nesting, termination and dispatcher ownership.</summary>
public sealed class DispatcherFrameTests
{
    /// <summary>Bounds isolated owner-thread tests and foreign-thread cleanup.</summary>
    private static readonly TimeSpan ThreadTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Uses the genuine legacy overload to stop a priority-ordered frame.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PriorityOrderedFrameLeavesLaterWorkQueued()
    {
        var calls = new List<string>();
        RunOnOwner(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var frame = new DispatcherFrame();
            _ = dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => calls.Add("background")));
            _ = dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(() => calls.Add("normal")));
            _ = dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() => frame.Continue = false));
            _ = dispatcher.BeginInvoke(() => calls.Add("remaining"), DispatcherPriority.SystemIdle);
            Dispatcher.PushFrame(frame);
            calls.Add("returned");
            dispatcher.Pump();
        });
        await Assert.That(calls).IsEquivalentTo(["normal", "background", "returned", "remaining"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Allows explicit nested frames and operation waits inside an ordinary pump.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task NestedFrameRunsDuringPumpAndRestoresPumpGuard()
    {
        var calls = new List<string>();
        RunOnOwner(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            _ = dispatcher.BeginInvoke(() =>
            {
                calls.Add("outer");
                var frame = new DispatcherFrame();
                _ = dispatcher.BeginInvoke(() =>
                {
                    var operation = dispatcher.InvokeAsync(() => calls.Add("waited"));
                    _ = operation.Wait();
                    frame.Continue = false;
                });
                Dispatcher.PushFrame(frame);
                calls.Add("resumed");
            });
            dispatcher.Pump();
            _ = dispatcher.BeginInvoke(() => calls.Add("after"));
            dispatcher.Pump();
        });
        await Assert.That(calls).IsEquivalentTo(["outer", "waited", "resumed", "after"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Stops idle processing when another thread changes the continuation flag.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ForeignContinueWriteStopsIdleFrame()
    {
        var stopped = false;
        RunOnOwner(() =>
        {
            var frame = new DispatcherFrame();
            using var entered = new ManualResetEventSlim();
            var worker = new Thread(() =>
            {
                if (!entered.Wait(ThreadTimeout))
                {
                    return;
                }

                frame.Continue = false;
            }) { IsBackground = true };
            _ = Dispatcher.CurrentDispatcher.BeginInvoke(entered.Set);
            worker.Start();
            Dispatcher.PushFrame(frame);
            stopped = !frame.Continue && worker.Join(ThreadTimeout);
        });
        await Assert.That(stopped).IsTrue();
    }

    /// <summary>Exits cooperative nesting while allowing an opt-out frame to finish explicitly.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ExitAllFramesHonorsOptOutAndResetsAfterOutermostReturn()
    {
        var observed = false;
        RunOnOwner(() =>
        {
            var outer = new DispatcherFrame();
            _ = Dispatcher.CurrentDispatcher.BeginInvoke(() =>
            {
                var inner = new DispatcherFrame(false);
                _ = Dispatcher.CurrentDispatcher.BeginInvoke(() =>
                {
                    Dispatcher.ExitAllFrames();
                    observed = inner.Continue && !outer.Continue;
                    inner.Continue = false;
                });
                Dispatcher.PushFrame(inner);
            });
            Dispatcher.PushFrame(outer);
            observed &= outer.Continue;
            Dispatcher.ExitAllFrames();
            observed &= outer.Continue;
            outer.Continue = false;
            Dispatcher.PushFrame(outer);
        });
        await Assert.That(observed).IsTrue();
    }

    /// <summary>Allows handled failures and restores frame state after unhandled failures.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ExceptionsRestoreFrameAndPumpState()
    {
        var restored = false;
        var expected = new InvalidOperationException("frame callback");
        var failures = new List<DispatcherOperation>();
        RunOnOwner(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var frame = new DispatcherFrame();
            failures.Add(dispatcher.BeginInvoke(() => throw expected));
            try
            {
                Dispatcher.PushFrame(frame);
            }
            catch (InvalidOperationException exception) when (ReferenceEquals(exception, expected))
            {
                dispatcher.UnhandledException += static (_, args) => args.Handled = true;
                failures.Add(dispatcher.BeginInvoke(() => throw expected));
                _ = dispatcher.BeginInvoke(() => frame.Continue = false);
                Dispatcher.PushFrame(frame);
                _ = dispatcher.BeginInvoke(() => restored = true);
                dispatcher.Pump();
            }
        });
        await Assert.That(restored).IsTrue();
        foreach (var operation in failures)
        {
            await Assert.That(operation.Task.Exception?.InnerException).IsSameReferenceAs(expected);
        }
    }

    /// <summary>Ends a default frame at shutdown and rejects subsequent frames.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ShutdownStopsDefaultFrameAndRejectsReentry()
    {
        var stopped = false;
        RunOnOwner(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var frame = new DispatcherFrame();
            _ = dispatcher.BeginInvoke(dispatcher.InvokeShutdown);
            Dispatcher.PushFrame(frame);
            stopped = !frame.Continue;
            try
            {
                Dispatcher.PushFrame(new());
                stopped = false;
            }
            catch (InvalidOperationException)
            {
                // A finished dispatcher cannot enter another frame.
            }
        });
        await Assert.That(stopped).IsTrue();
    }

    /// <summary>Allows an opt-out frame to outlive shutdown until a foreign explicit stop.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OptOutFrameRequiresExplicitStopAfterShutdown()
    {
        var continuedAfterShutdown = false;
        RunOnOwner(() =>
        {
            var dispatcher = Dispatcher.CurrentDispatcher;
            var frame = new DispatcherFrame(false);
            using var shutdown = new ManualResetEventSlim();
            var worker = new Thread(() =>
            {
                if (!shutdown.Wait(ThreadTimeout))
                {
                    return;
                }

                frame.Continue = false;
            }) { IsBackground = true };
            worker.Start();
            _ = dispatcher.BeginInvoke(() =>
            {
                dispatcher.InvokeShutdown();
                continuedAfterShutdown = frame.Continue;
                shutdown.Set();
            });
            Dispatcher.PushFrame(frame);
            continuedAfterShutdown &= worker.Join(ThreadTimeout);
        });
        await Assert.That(continuedAfterShutdown).IsTrue();
    }

    /// <summary>Requires current-dispatcher ownership and validates legacy arguments.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FrameOwnershipAndLegacyArgumentsAreValidated()
    {
        DispatcherFrame? foreign = null;
        RunOnOwner(() => foreign = new());
        await Assert.That(() => Dispatcher.PushFrame(foreign!)).Throws<InvalidOperationException>();
        await Assert.That(static () => Dispatcher.PushFrame(null!)).Throws<ArgumentNullException>();
        var dispatcher = new Dispatcher();
        await Assert.That(() => dispatcher.BeginInvoke(DispatcherPriority.Normal, (Delegate)null!)).Throws<ArgumentNullException>();
        await Assert.That(() => dispatcher.BeginInvoke(DispatcherPriority.Invalid, new Action(static () => { }))).Throws<InvalidEnumArgumentException>();
    }

    /// <summary>Preserves a result returned by the priority-first legacy delegate.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PriorityFirstDelegateRetainsResult()
    {
        var dispatcher = new Dispatcher();
        var expected = new object();
        var operation = dispatcher.BeginInvoke(DispatcherPriority.Background, new Func<object>(() => expected));
        dispatcher.Pump();
        await Assert.That(operation.Result).IsSameReferenceAs(expected);
        await Assert.That(operation.Status).IsEqualTo(DispatcherOperationStatus.Completed);
    }

    /// <summary>Runs isolated dispatcher ownership with bounded failure propagation.</summary>
    /// <param name="action">The owner-thread test body.</param>
    private static void RunOnOwner(Action action)
    {
        Exception? failure = null;
        var owner = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        owner.Start();
        if (!owner.Join(ThreadTimeout))
        {
            throw new TimeoutException("The dispatcher frame test did not finish within its timeout.");
        }

        if (failure is null)
        {
            return;
        }

        ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
