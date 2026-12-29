// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.Tests;

/// <summary>Exercises managed work and cancellation during a native validation alert.</summary>
public sealed class FolderDialogModalPumpTests
{
    /// <summary>The work budget for a callback and a subsequent queued operation.</summary>
    private const int TwoOperationBudget = 2;

    /// <summary>Bounds the dispatcher-thread shutdown test.</summary>
    private static readonly TimeSpan ThreadTimeout = TimeSpan.FromSeconds(5);

    /// <summary>A nested callback failure remains the first failure when its caller also throws.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedCallbackPreservesFirstFailure()
    {
        var guard = new FolderDialogCallbackGuard();
        var first = new InvalidOperationException("nested callback failed");
        var second = new InvalidOperationException("outer callback failed");
        var laterCalls = 0;
        guard.Run(() =>
        {
            guard.Run(() => throw first);
            throw second;
        });
        guard.Run(() => laterCalls++);

        Exception? observed = null;
        try
        {
            guard.ThrowIfFailed();
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        await Assert.That(observed).IsSameReferenceAs(first);
        await Assert.That(laterCalls).IsEqualTo(0);
    }

    /// <summary>A captured native callback failure interrupts the current dispatcher slice and aborts once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeFailureInterruptsDispatcherSlice()
    {
        var expected = new InvalidOperationException("native callback failed");
        var completion = new TaskCompletionSource<(Exception? Failure, bool Before, bool After, int Aborts)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
                var guard = new FolderDialogCallbackGuard();
                var later = false;
                var aborts = 0;
                _ = dispatcher.BeginInvoke(() => guard.Run(() => throw expected));
                _ = dispatcher.BeginInvoke(() => later = true);
                var pump = new FolderDialogModalPump(
                    static () => true,
                    () => PresentationRuntime.PumpNativeModalDispatcher(TwoOperationBudget, guard.ThrowIfFailed, CancellationToken.None),
                    () => aborts++,
                    CancellationToken.None);
                pump.Tick();
                var before = later;
                Exception? failure = null;
                try
                {
                    pump.ThrowIfFailed();
                }
                catch (InvalidOperationException exception)
                {
                    failure = exception;
                }

                PresentationRuntime.PumpNativeModalDispatcher(1);
                dispatcher.InvokeShutdown();
                completion.SetResult((failure, before, later, aborts));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        var result = await completion.Task.WaitAsync(ThreadTimeout);
        await Assert.That(result.Failure).IsSameReferenceAs(expected);
        await Assert.That(result.Before).IsFalse();
        await Assert.That(result.After).IsTrue();
        await Assert.That(result.Aborts).IsEqualTo(1);
    }

    /// <summary>Shutdown during a dispatcher slice aborts the active native modal loop once.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DispatcherShutdownDuringWorkAbortsOnce()
    {
        var completion = new TaskCompletionSource<(int Calls, int Aborts)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
                var calls = 0;
                var aborts = 0;
                _ = dispatcher.BeginInvoke(dispatcher.InvokeShutdown);
                var pump = new FolderDialogModalPump(
                    static () => true,
                    () =>
                    {
                        calls++;
                        PresentationRuntime.PumpNativeModalDispatcher(1);
                    },
                    () => aborts++,
                    CancellationToken.None,
                    () => dispatcher.HasShutdownStarted);
                pump.Tick();
                pump.Tick();
                pump.ThrowIfFailed();
                completion.SetResult((calls, aborts));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        var result = await completion.Task.WaitAsync(ThreadTimeout);
        await Assert.That(result.Calls).IsEqualTo(1);
        await Assert.That(result.Aborts).IsEqualTo(1);
    }

    /// <summary>Shutdown waits for a nested modal window to return before aborting its parent.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ShutdownWaitsUntilTargetIsCurrent()
    {
        var current = true;
        var stopping = false;
        var calls = 0;
        var aborts = 0;
        var pump = new FolderDialogModalPump(
            () => current,
            () =>
            {
                calls++;
                current = false;
                stopping = true;
            },
            () => aborts++,
            CancellationToken.None,
            () => stopping);
        pump.Tick();
        pump.Tick();
        var before = aborts;
        current = true;
        pump.Tick();
        pump.Tick();
        await Assert.That(before).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(aborts).IsEqualTo(1);
    }

    /// <summary>A native callback failure stops the panel pump and is rethrown after the frame exits.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CallbackFailureStopsPanelPumpAndPreservesException()
    {
        var expected = new InvalidOperationException("menu navigation failed");
        var guard = new FolderDialogCallbackGuard();
        var stopped = 0;
        var successfulCalls = 0;
        var laterCalls = 0;
        var pump = new FolderDialogModalPump(static () => true, guard.ThrowIfFailed, () => stopped++, CancellationToken.None);
        pump.Tick();
        guard.Run(() => successfulCalls++);
        guard.Run(() => throw expected);
        guard.Run(() => laterCalls++);
        pump.Tick();
        pump.Tick();
        Exception? observed = null;
        try
        {
            pump.ThrowIfFailed();
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        await Assert.That(stopped).IsEqualTo(1);
        await Assert.That(successfulCalls).IsEqualTo(1);
        await Assert.That(laterCalls).IsEqualTo(0);
        await Assert.That(observed).IsSameReferenceAs(expected);
    }

    /// <summary>The platform bridge processes a bounded slice inside an already active dispatcher pump.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeModalBridgePumpsInsideActiveDispatcher()
    {
        // This slice has exactly one slot. A runner thread can have unrelated work
        // pending on its dispatcher, including timers promoted by the nested pump.
        var completion = new TaskCompletionSource<List<string>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
                var calls = new List<string>();
                try
                {
                    _ = dispatcher.BeginInvoke(() =>
                    {
                        _ = dispatcher.BeginInvoke(() => calls.Add("nested"));
                        _ = dispatcher.BeginInvoke(() => calls.Add("remaining"));
                        PresentationRuntime.PumpNativeModalDispatcher(1);
                        calls.Add("resumed");
                    });
                    dispatcher.Pump();
                }
                finally
                {
                    dispatcher.InvokeShutdown();
                }

                completion.SetResult(calls);
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        }) { IsBackground = true };
        thread.Start();
        var events = await completion.Task.WaitAsync(ThreadTimeout);
        await Assert.That(events).IsEquivalentTo(["nested", "resumed", "remaining"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }

    /// <summary>Owner closure aborts the target after managed work and prevents further ticks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task OwnerClosureDuringWorkAbortsOnce()
    {
        using var owner = new CancellationTokenSource();
        var calls = 0;
        var aborts = 0;
        var pump = new FolderDialogModalPump(
            static () => true,
            () =>
            {
                calls++;
                _ = owner.CancelAsync();
            },
            () => aborts++,
            owner.Token);

        pump.Tick();
        pump.Tick();
        pump.ThrowIfFailed();

        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(aborts).IsEqualTo(1);
    }

    /// <summary>Another active modal window is never aborted on behalf of the target alert.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationWaitsUntilTargetIsCurrent()
    {
        using var owner = new CancellationTokenSource();
        var current = false;
        var calls = 0;
        var aborts = 0;
        var pump = new FolderDialogModalPump(() => current, () => calls++, () => aborts++, owner.Token);
        await owner.CancelAsync();

        pump.Tick();
        var before = aborts;
        current = true;
        pump.Tick();

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(aborts).IsEqualTo(1);
    }

    /// <summary>A nested native loop cannot recursively run the enclosing timer callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedTickDoesNotReenterManagedWork()
    {
        const int ExpectedCalls = 2;
        var calls = 0;
        FolderDialogModalPump? pump = null;
        pump = new(
            static () => true,
            () =>
            {
                calls++;
                pump!.Tick();
            },
            static () => { },
            CancellationToken.None);

        pump.Tick();
        pump.Tick();

        await Assert.That(calls).IsEqualTo(ExpectedCalls);
    }

    /// <summary>Exceptions are deferred until after the native callback and modal loop return.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DispatcherFailureAbortsAndPreservesException()
    {
        var expected = new InvalidOperationException("dispatcher failed");
        var aborts = 0;
        var pump = new FolderDialogModalPump(static () => true, () => throw expected, () => aborts++, CancellationToken.None);

        pump.Tick();
        pump.Tick();
        Exception? observed = null;
        try
        {
            pump.ThrowIfFailed();
        }
        catch (InvalidOperationException exception)
        {
            observed = exception;
        }

        await Assert.That(aborts).IsEqualTo(1);
        await Assert.That(observed).IsSameReferenceAs(expected);
    }

    /// <summary>If work entered another modal window, cancellation waits for the target to resume.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationDuringNestedModalDoesNotAbortIt()
    {
        using var owner = new CancellationTokenSource();
        var current = true;
        var aborts = 0;
        var pump = new FolderDialogModalPump(
            () => current,
            () =>
            {
                current = false;
                _ = owner.CancelAsync();
            },
            () => aborts++,
            owner.Token);

        pump.Tick();
        var before = aborts;
        current = true;
        pump.Tick();

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(aborts).IsEqualTo(1);
    }
}
