// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Matches the genuine WPF dispatcher-only native retirement boundary.</summary>
public sealed partial class CollectedWindowHostShutdownTests
{
    /// <summary>A Window retains its native source through public Finished handlers without close events.</summary>
    /// <param name="outerFrame">Whether an existing dispatcher frame delays finalization.</param>
    /// <returns>The asynchronous assertions over its real owner dispatcher.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DispatcherRetiresNativeSourceAfterFinishedWithoutManagedClose(bool outerFrame)
    {
        var result = await OnUiThread(() =>
        {
            var factory = new HostFactory(null);
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            window.Show();
            var dispatcher = window.Dispatcher;
            var closing = 0;
            var closed = 0;
            var visibleDuringFinished = false;
            var nativeDuringFinished = false;
            var visibleAtReturn = false;
            var finishedAtReturn = false;
            window.Closing += (_, _) => closing++;
            window.Closed += (_, _) => closed++;
            dispatcher.ShutdownFinished += (_, _) =>
            {
                visibleDuringFinished = window.IsVisible;
                nativeDuringFinished = factory.Host!.IsOpen;
            };
            void Shutdown()
            {
                dispatcher.InvokeShutdown();
                visibleAtReturn = window.IsVisible;
                finishedAtReturn = dispatcher.HasShutdownFinished;
            }

            if (outerFrame)
            {
                _ = dispatcher.BeginInvoke(Shutdown);
                Dispatcher.Run();
            }
            else
            {
                Shutdown();
            }

            return (closing, closed, visibleDuringFinished, nativeDuringFinished, visibleAtReturn, finishedAtReturn,
                window.IsVisible, HostCleared: window.NativeHost is null, factory.Host!.Disposals);
        });
        await Assert.That(result.closing).IsEqualTo(0);
        await Assert.That(result.closed).IsEqualTo(0);
        await Assert.That(result.visibleDuringFinished).IsTrue();
        await Assert.That(result.nativeDuringFinished).IsTrue();
        await Assert.That(result.visibleAtReturn).IsEqualTo(outerFrame);
        await Assert.That(result.finishedAtReturn).IsEqualTo(!outerFrame);
        await Assert.That(result.IsVisible).IsFalse();
        await Assert.That(result.HostCleared).IsTrue();
        await Assert.That(result.Disposals).IsEqualTo(1);
    }

    /// <summary>A failing Finished callback cannot prevent native cleanup or replace its original failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FinishedFailureStillRetiresNativeSourceOnce()
    {
        var expected = new InvalidOperationException("public finished failure");
        var result = await OnUiThread(() =>
        {
            var factory = new HostFactory(new InvalidOperationException("later host failure"));
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            window.Show();
            var dispatcher = window.Dispatcher;
            dispatcher.ShutdownFinished += (_, _) => throw expected;
            var failure = CaptureFailure(dispatcher.InvokeShutdown);
            return (failure, dispatcher.HasShutdownFinished, HostCleared: window.NativeHost is null, factory.Host!.Disposals);
        });
        await Assert.That(result.failure).IsSameReferenceAs(expected);
        await Assert.That(result.HasShutdownFinished).IsTrue();
        await Assert.That(result.HostCleared).IsTrue();
        await Assert.That(result.Disposals).IsEqualTo(1);
    }

    /// <summary>A failing native lifetime observer cannot skip later owner cancellations or host retirement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThrowingNativeLifetimeObserverDoesNotSkipLaterObservers()
    {
        var expected = new InvalidOperationException("first native lifetime observer");
        var result = await OnUiThread(() =>
        {
            var factory = new HostFactory(null);
            PresentationRuntime.HostFactory = factory;
            var window = new Window();
            window.Show();
            var later = 0;
            RegisterRetirementObserver(window, (_, _) => throw expected);
            RegisterRetirementObserver(window, (_, _) => later++);
            var failure = CaptureFailure(window.Dispatcher.InvokeShutdown);
            return (failure, later, HostCleared: window.NativeHost is null, factory.Host!.Disposals);
        });
        await Assert.That(result.failure).IsSameReferenceAs(expected);
        await Assert.That(result.later).IsEqualTo(1);
        await Assert.That(result.HostCleared).IsTrue();
        await Assert.That(result.Disposals).IsEqualTo(1);
    }

    /// <summary>Attaches an internal native lifetime observer through the established reflection test seam.</summary>
    /// <param name="window">The actual hosted window.</param>
    /// <param name="handler">The native lifetime observer.</param>
    private static void RegisterRetirementObserver(Window window, EventHandler handler)
    {
        var add = typeof(Window).GetEvent("NativeSourceRetiring", BindingFlags.Instance | BindingFlags.NonPublic)?.GetAddMethod(true)
            ?? throw new InvalidOperationException("The native lifetime signal was not found.");
        _ = add.Invoke(window, [handler]);
    }
}
