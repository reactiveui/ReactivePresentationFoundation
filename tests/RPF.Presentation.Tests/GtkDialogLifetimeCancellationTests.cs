// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Verifies cross-thread cancellation of GTK dialog frames.</summary>
public sealed class GtkDialogLifetimeCancellationTests
{
    /// <summary>The number of concurrent frame registrations.</summary>
    private const int FrameCount = 64;

    /// <summary>The maximum wait for asynchronous operations.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    /// <summary>A previously cancelled token stops frames as they register.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancelledTokenStopsNewFrames()
    {
        using var source = new CancellationTokenSource();
        await source.CancelAsync();
        using var lifetime = CreateLifetime(source.Token);
        var frame = new DispatcherFrame();
        AddFrame(lifetime, frame);
        await Assert.That(IsCancelled(lifetime)).IsTrue();
        await Assert.That(frame.Continue).IsFalse();
    }

    /// <summary>Cancellation on another thread wakes an active dispatcher frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ForeignCancellationWakesActiveFrame()
    {
        using var source = new CancellationTokenSource();
        using var lifetime = CreateLifetime(source.Token);
        var frame = new DispatcherFrame(exitWhenRequested: false);
        AddFrame(lifetime, frame);
        using var watchdog = new CancellationTokenSource(Timeout);
        await using var registration = watchdog.Token.UnsafeRegister(static state => ((DispatcherFrame)state!).Continue = false, frame);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(() => entered.SetResult());
        var cancel = Task.Run(async () =>
        {
            await entered.Task.WaitAsync(Timeout);
            await source.CancelAsync();
        });
        Dispatcher.PushFrame(frame);
        await cancel.WaitAsync(Timeout);
        await Assert.That(watchdog.IsCancellationRequested).IsFalse();
        await Assert.That(IsCancelled(lifetime)).IsTrue();
        await Assert.That(frame.Continue).IsFalse();
    }

    /// <summary>Cancellation racing registrations stops every registered frame.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationAndRegistrationRaceStopsEveryFrame()
    {
        using var source = new CancellationTokenSource();
        using var lifetime = CreateLifetime(source.Token);
        var frames = new DispatcherFrame[FrameCount];
        var operations = new Task[FrameCount + 1];
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        for (var index = 0; index < FrameCount; index++)
        {
            var frame = new DispatcherFrame();
            frames[index] = frame;
            operations[index] = Task.Run(async () =>
            {
                await start.Task;
                AddFrame(lifetime, frame);
            });
        }

        operations[FrameCount] = Task.Run(async () =>
        {
            await start.Task;
            await source.CancelAsync();
        });
        start.SetResult();
        await Task.WhenAll(operations).WaitAsync(Timeout);
        await Assert.That(IsCancelled(lifetime)).IsTrue();
        foreach (var frame in frames)
        {
            await Assert.That(frame.Continue).IsFalse();
        }
    }

    /// <summary>External cancellation leaves a previously removed frame active.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CancellationDoesNotStopRemovedFrame()
    {
        using var source = new CancellationTokenSource();
        using var lifetime = CreateLifetime(source.Token);
        var active = new DispatcherFrame();
        var removed = new DispatcherFrame();
        AddFrame(lifetime, active);
        AddFrame(lifetime, removed);
        RemoveFrame(lifetime, removed);
        await source.CancelAsync();
        await Assert.That(active.Continue).IsFalse();
        await Assert.That(removed.Continue).IsTrue();
    }

    /// <summary>Disposing unregisters the external cancellation callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DisposedLifetimeIgnoresLaterTokenCancellation()
    {
        using var source = new CancellationTokenSource();
        var lifetime = CreateLifetime(source.Token);
        var frame = new DispatcherFrame();
        AddFrame(lifetime, frame);
        lifetime.Dispose();
        await source.CancelAsync();
        await Assert.That(IsCancelled(lifetime)).IsFalse();
        await Assert.That(frame.Continue).IsTrue();
    }

    /// <summary>Creates a token-backed lifetime without exposing it as public API.</summary>
    /// <param name="token">The external cancellation token.</param>
    /// <returns>The lifetime.</returns>
    private static IDisposable CreateLifetime(CancellationToken token)
    {
        var type = typeof(CommonDialog).Assembly.GetType("Microsoft.Win32.GtkDialogOwnerLifetime", throwOnError: true)!;
        return (IDisposable)Activator.CreateInstance(type, BindingFlags.Instance | BindingFlags.NonPublic, null, [null, token], null)!;
    }

    /// <summary>Registers a frame on the internal lifetime.</summary>
    /// <param name="lifetime">The lifetime.</param>
    /// <param name="frame">The frame to register.</param>
    private static void AddFrame(IDisposable lifetime, DispatcherFrame frame) =>
        lifetime.GetType().GetMethod(nameof(AddFrame), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(lifetime, [frame]);

    /// <summary>Removes a frame from the internal lifetime.</summary>
    /// <param name="lifetime">The lifetime.</param>
    /// <param name="frame">The frame to remove.</param>
    private static void RemoveFrame(IDisposable lifetime, DispatcherFrame frame) =>
        lifetime.GetType().GetMethod(nameof(RemoveFrame), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(lifetime, [frame]);

    /// <summary>Reads the cancellation state.</summary>
    /// <param name="lifetime">The lifetime.</param>
    /// <returns>Whether the lifetime is cancelled.</returns>
    private static bool IsCancelled(IDisposable lifetime) =>
        (bool)lifetime.GetType().GetProperty(nameof(IsCancelled), BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(lifetime)!;
}
