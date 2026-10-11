// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace RPF.Platform.Linux.Tests;

/// <summary>Checks native size constraints against a running Wayland compositor.</summary>
[NotInParallel]
public sealed class WaylandSizeConstraintsIntegrationTests
{
    /// <summary>The minimum logical height requested of the compositor.</summary>
    private const double MinimumHeight = 400;

    /// <summary>A top-level requested below its minimum reports a usable native height.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeWindowHonorsInitialMinimumHeight()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")))
        {
            Skip.Test("No Wayland compositor is running in this session.");
        }

        var (open, status, scale, height) = await Task.Run(static () => ObserveNativeHeight(false));
        await Assert.That(open).IsTrue();
        await Assert.That(status).IsGreaterThanOrEqualTo(0);
        await Assert.That(scale).IsGreaterThan(0D);
        await Assert.That(height).IsGreaterThanOrEqualTo(MinimumHeight);
    }

    /// <summary>Raising the minimum after showing the window updates its reported native size.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeWindowHonorsRaisedMinimumHeight()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")))
        {
            Skip.Test("No Wayland compositor is running in this session.");
        }

        var (open, status, scale, height) = await Task.Run(static () => ObserveNativeHeight(true));
        await Assert.That(open).IsTrue();
        await Assert.That(status).IsGreaterThanOrEqualTo(0);
        await Assert.That(scale).IsGreaterThan(0D);
        await Assert.That(height).IsGreaterThanOrEqualTo(MinimumHeight);
    }

    /// <summary>Creates and pumps the host on its owning thread.</summary>
    /// <param name="changeAfterShow">Whether to raise the minimum after showing.</param>
    /// <returns>The open state, geometry status, scale and native logical client height.</returns>
    private static (bool Open, int Status, double Scale, double Height) ObserveNativeHeight(bool changeAfterShow)
    {
        const int windowWidth = 320;
        const int initialHeight = 200;
        const int pumpMilliseconds = 500;
        const int intervalMilliseconds = 10;
        const uint geometryVersion = 2;
        const uint geometrySize = 80;
        using var backend = new WaylandNativeWindowBackend();
        PlatformWpfBootstrap.Initialize(backend);
        var window = new Window { Width = windowWidth, Height = initialHeight, MinHeight = changeAfterShow ? 0 : MinimumHeight };
        var factory = PresentationRuntime.HostFactory ?? throw new InvalidOperationException("Missing presentation host factory.");
        using var host = (PlatformWpfWindow)factory.Create(window);
        host.Show();
        if (changeAfterShow)
        {
            window.MinHeight = MinimumHeight;
        }

        using ManualResetEventSlim pace = new(false);
        var start = Stopwatch.GetTimestamp();
        while (host.IsOpen && Stopwatch.GetElapsedTime(start).TotalMilliseconds < pumpMilliseconds)
        {
            host.Pump();
            _ = pace.Wait(intervalMilliseconds);
        }

        var identity = host.GetBackendHandle(backend);
        _ = backend.Poll(identity, out var state);
        var status = backend.GetGeometry(identity, geometryVersion, geometrySize, out var geometry);
        return (host.IsOpen, status, geometry.Scale, state.Height / geometry.Scale);
    }
}
