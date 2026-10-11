// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using SkiaSharp;

namespace RPF.Platform.Linux.Tests;

/// <summary>Checks real Skia window presentations using compositor-imported GPU buffers.</summary>
[NotInParallel]
public sealed class WaylandGpuPresentationTests
{
    /// <summary>The initial logical width of the test window.</summary>
    private const int WindowWidth = 320;

    /// <summary>The logical height of the test window.</summary>
    private const int WindowHeight = 240;

    /// <summary>Limits the owner-thread wait for presentation.</summary>
    private static readonly TimeSpan PresentTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Verifies release and reuse of the direct GPU buffers through multiple renders and a resize.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DmaBufferPresentationSurvivesResizeAndReuse()
    {
        RequireDmaBufferCompositor();
        using var timeout = new CancellationTokenSource(PresentTimeout);
        var allDirect = await Task.Run(() => PresentFrames(timeout.Token), timeout.Token);
        await Assert.That(allDirect).IsTrue();
    }

    /// <summary>Checks that the steady GPU handoff allocates no managed memory after setup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WarmedGpuHandoffDoesNotAllocate()
    {
        RequireDmaBufferCompositor();
        using var timeout = new CancellationTokenSource(PresentTimeout);
        var bytes = await Task.Run(() => ObserveAllocations(timeout.Token), timeout.Token);
        await Assert.That(bytes).IsEqualTo(0L);
    }

    /// <summary>Enables assertions that require an actual GPU buffer import.</summary>
    private static void RequireDmaBufferCompositor()
    {
        if (Environment.GetEnvironmentVariable("RPF_TEST_WAYLAND_DMABUF") != "1")
        {
            Skip.Test("Run under a private DMA-BUF-capable Wayland compositor with RPF_TEST_WAYLAND_DMABUF=1.");
        }
    }

    /// <summary>Measures the warmed handoff independently of host layout and invalidation.</summary>
    /// <param name="cancellationToken">Bounds the wait for released buffers.</param>
    /// <returns>The allocated bytes measured during successful handoffs.</returns>
    private static long ObserveAllocations(CancellationToken cancellationToken)
    {
        const int Warmup = 20;
        const int Measure = 12;
        using var backend = new WaylandNativeWindowBackend();
        var handle = backend.Create("Wayland GPU allocations"u8, WindowWidth, WindowHeight);
        INativeGpuFrameBackend gpu = backend;
        Action<SKCanvas> draw = static canvas => canvas.Clear(SKColors.Red);
        var frames = 0;
        var bytes = 0L;
        while (frames < Warmup + Measure)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _ = backend.Poll(handle, out var frame);
            var start = GC.GetAllocatedBytesForCurrentThread();
            var outcome = gpu.PresentGpu(handle, (int)frame.Width, (int)frame.Height, draw, allowSoftware: false);
            var allocated = GC.GetAllocatedBytesForCurrentThread() - start;
            if (outcome == NativeGpuFrameStatus.Unsupported)
            {
                throw new InvalidOperationException("The compositor did not accept GPU buffers.");
            }

            if (outcome != NativeGpuFrameStatus.Presented)
            {
                continue;
            }

            if (frames >= Warmup)
            {
                bytes += allocated;
            }

            frames++;
        }

        return bytes;
    }

    /// <summary>Creates and presents an actual Wayland window on its owning thread.</summary>
    /// <param name="cancellationToken">Bounds the wait for frame presentation.</param>
    /// <returns>Whether each frame used direct presentation.</returns>
    private static bool PresentFrames(CancellationToken cancellationToken)
    {
        const int ResizedWidth = 384;
        const int Repaints = 5;
        using var backend = new WaylandNativeWindowBackend();
        var content = new Border { Background = Brushes.Blue };
        var window = new Window { Width = WindowWidth, Height = WindowHeight, Content = content };
        using var host = new PlatformWpfWindow(window, backend, null, new());
        host.Show();
        var direct = PumpNextFrame(host, 0, cancellationToken);
        for (var index = 0; index < Repaints; index++)
        {
            var previous = host.PresentedFrames;
            content.Background = ReferenceEquals(content.Background, Brushes.Blue) ? Brushes.Red : Brushes.Blue;
            host.Invalidate();
            direct &= PumpNextFrame(host, previous, cancellationToken);
        }

        var handle = host.GetBackendHandle(backend);
        _ = backend.Poll(handle, out var original);
        ((IWindowResizeHost)host).RequestSize(ResizedWidth, WindowHeight);
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            _ = backend.Poll(handle, out var state);
            if (state.Width != original.Width)
            {
                break;
            }
        }
        while (true);

        var last = host.PresentedFrames;
        host.Invalidate();
        return PumpNextFrame(host, last, cancellationToken) && direct;
    }

    /// <summary>Pumps the native events until the next frame is committed.</summary>
    /// <param name="host">The window's host.</param>
    /// <param name="previous">The frame count before invalidating.</param>
    /// <param name="cancellationToken">Bounds the wait for the new frame.</param>
    /// <returns>Whether the new frame used direct presentation.</returns>
    private static bool PumpNextFrame(PlatformWpfWindow host, long previous, CancellationToken cancellationToken)
    {
        while (host.PresentedFrames <= previous)
        {
            cancellationToken.ThrowIfCancellationRequested();
            host.Pump();
        }

        return host.PresentedNativeGpuFrame;
    }
}
