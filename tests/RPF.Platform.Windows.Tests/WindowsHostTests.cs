// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace RPF.Platform.Windows.Tests;

/// <summary>Runs the real presentation host over the managed Win32 backend; skipped off Windows.</summary>
public class WindowsHostTests
{
    /// <summary>The milliseconds the host is pumped so several frames are presented.</summary>
    private const int PumpMilliseconds = 500;

    /// <summary>The milliseconds between pumps.</summary>
    private const int PumpIntervalMilliseconds = 10;

    /// <summary>The window width.</summary>
    private const double WindowWidth = 320;

    /// <summary>The window height.</summary>
    private const double WindowHeight = 200;

    /// <summary>A window with a button opens, lays out and presents frames through the managed backend.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task WindowWithContentPresentsFrames()
    {
        SkipOffWindows();

        // The host and its native window are thread-affine, so create, pump and dispose them on one thread.
        var (isOpen, frames) = await Task.Run(RunHost);

        await Assert.That(isOpen).IsTrue();
        await Assert.That(frames).IsGreaterThan(0L);
    }

    /// <summary>Text published through the backend reads back unchanged.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task ClipboardTextRoundTrips()
    {
        SkipOffWindows();

        using var backend = new WindowsNativeWindowBackend();
        List<(string Name, byte[] Data)> records = [("UnicodeText", "héllo wörld"u8.ToArray())];

        var setStatus = backend.SetClipboard(ClipboardPacket.Encode(records), persist: false);
        var getStatus = backend.GetClipboard(out var packet);

        await Assert.That(setStatus).IsEqualTo(0);
        await Assert.That(getStatus).IsEqualTo(0);
        var decoded = ClipboardPacket.Decode(packet);
        await Assert.That(decoded).IsNotNull();
        await Assert.That(decoded!.Exists(static record => record.Name == "UnicodeText" && record.Data.AsSpan().SequenceEqual("héllo wörld"u8))).IsTrue();
    }

    /// <summary>Opens a window, pumps it for a while and reports its state.</summary>
    /// <returns>Whether the window is still open and how many frames were presented.</returns>
    private static (bool IsOpen, long Frames) RunHost()
    {
        using var backend = new WindowsNativeWindowBackend();
        PlatformWpfBootstrap.Initialize(backend);
        var window = new Window
        {
            Title = "RPF managed Win32 host",
            Width = WindowWidth,
            Height = WindowHeight,
            Content = new Button { Content = "Hello from managed Win32" },
        };

        var factory = PresentationRuntime.HostFactory ?? throw new InvalidOperationException("Bootstrap did not install a host factory.");
        using var host = (PlatformWpfWindow)factory.Create(window);
        host.Show();
        using ManualResetEventSlim pace = new(false);
        var start = Stopwatch.GetTimestamp();
        while (host.IsOpen && Stopwatch.GetElapsedTime(start).TotalMilliseconds < PumpMilliseconds)
        {
            host.Pump();
            _ = pace.Wait(PumpIntervalMilliseconds);
        }

        return (host.IsOpen, host.PresentedFrames);
    }

    /// <summary>Skips the test when the platform is not Windows.</summary>
    private static void SkipOffWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        Skip.Test("The Win32 backend runs only on Windows.");
    }
}
