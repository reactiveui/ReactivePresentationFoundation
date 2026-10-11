// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Threading;

namespace RPF.Platform.Linux.Tests;

/// <summary>Exercises managed capture on real Wayland windows without synthesizing desktop input.</summary>
[NotInParallel]
public sealed class WaylandManagedCaptureTests
{
    /// <summary>The logical window width.</summary>
    private const int WindowWidth = 320;

    /// <summary>The logical window height.</summary>
    private const int WindowHeight = 200;

    /// <summary>The bounded presentation interval.</summary>
    private const int PumpMilliseconds = 500;

    /// <summary>The delay between presentation pumps.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>Temporary detachment preserves ownership and source-qualified cancellation releases it.</summary>
    /// <param name="deactivate">Whether to report source deactivation instead of capture cancellation.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RealWaylandSourceRetainsAndReleasesManagedCapture(bool deactivate)
    {
        if (Environment.GetEnvironmentVariable("RPF_TEST_WAYLAND_CAPTURE") != "1" ||
            string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")))
        {
            Skip.Test("Set RPF_TEST_WAYLAND_CAPTURE=1 under a private Wayland compositor.");
        }

        var observed = await Task.Run(() => Observe(deactivate));
        await Assert.That(observed.Open).IsTrue();
        await Assert.That(observed.Frames).IsGreaterThan(0L);
        await Assert.That(observed.NativeCapture).IsFalse();
        await Assert.That(observed.SourceAttached).IsTrue();
        await Assert.That(observed.Acquired).IsTrue();
        await Assert.That(observed.Retained).IsTrue();
        await Assert.That(observed.Canceled).IsTrue();
        await Assert.That(observed.Reacquired).IsTrue();
        await Assert.That(observed.Released).IsTrue();
        await Assert.That(observed.SourceRetired).IsTrue();
    }

    /// <summary>Creates, pumps and closes the native host on its owning thread.</summary>
    /// <param name="deactivate">The source-qualified cancellation to exercise.</param>
    /// <returns>Observations collected before leaving the owning thread.</returns>
    private static Observation Observe(bool deactivate)
    {
        LinuxWpfBootstrap.Initialize();
        var target = new Button { Content = "Managed capture" };
        var window = new Window { Title = "RPF private Wayland capture", Width = WindowWidth, Height = WindowHeight, Content = target };
        try
        {
            window.Show();
            var host = (PlatformWpfWindow)(window.NativeHost ?? throw new InvalidOperationException("Window has no host."));
            PresentFrames(host);

            var sourceAttached = PresentationSource.FromVisual(target) is not null;
            WindowPointerRouter.SourceActivated(window);
            var acquired = target.CaptureMouse();
            window.Content = null;
            window.Content = target;
            Dispatcher.CurrentDispatcher.Pump();
            var retained = ReferenceEquals(Mouse.Captured, target) && target.IsMouseCaptured && window.IsMouseCaptureWithin;
            window.Content = null;
            _ = deactivate ? WindowPointerRouter.SourceDeactivated(window) : WindowPointerRouter.CaptureCanceled(window);
            var canceled = Mouse.Captured is null && !target.IsMouseCaptured && !window.IsMouseCaptureWithin;
            window.Content = target;
            WindowPointerRouter.SourceActivated(window);
            var reacquired = target.CaptureMouse();
            target.ReleaseMouseCapture();
            var released = Mouse.Captured is null && !target.IsMouseCaptured && !window.IsMouseCaptureWithin;
            var result = new Observation(
                host.IsOpen,
                host.PresentedFrames,
                ((IMouseCaptureWindowHost)host).SupportsMouseCapture,
                sourceAttached,
                acquired,
                retained,
                canceled,
                reacquired,
                released,
                false);
            window.Close();
            return result with { SourceRetired = PresentationSource.FromVisual(window) is null };
        }
        finally
        {
            _ = Mouse.Capture(null);
            window.Close();
        }
    }

    /// <summary>Presents frames through the real native host.</summary>
    /// <param name="host">The window host on its owning thread.</param>
    private static void PresentFrames(PlatformWpfWindow host)
    {
        using ManualResetEventSlim pace = new(false);
        var start = Stopwatch.GetTimestamp();
        while (host.IsOpen && Stopwatch.GetElapsedTime(start).TotalMilliseconds < PumpMilliseconds)
        {
            host.Pump();
            _ = pace.Wait(PumpIntervalMilliseconds);
        }
    }

    /// <summary>Records native presentation and managed capture observations.</summary>
    /// <param name="Open">Whether the native window remained open.</param>
    /// <param name="Frames">The number of presented frames.</param>
    /// <param name="NativeCapture">Whether the host supports native capture.</param>
    /// <param name="SourceAttached">Whether the target had a presentation source.</param>
    /// <param name="Acquired">Whether managed capture succeeded.</param>
    /// <param name="Retained">Whether temporary detachment retained capture.</param>
    /// <param name="Canceled">Whether source cancellation cleared capture.</param>
    /// <param name="Reacquired">Whether subsequent capture succeeded.</param>
    /// <param name="Released">Whether explicit release cleared capture.</param>
    /// <param name="SourceRetired">Whether closing retired the source.</param>
    private sealed record Observation(
        bool Open,
        long Frames,
        bool NativeCapture,
        bool SourceAttached,
        bool Acquired,
        bool Retained,
        bool Canceled,
        bool Reacquired,
        bool Released,
        bool SourceRetired);
}
