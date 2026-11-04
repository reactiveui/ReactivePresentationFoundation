// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;
using RPF.Gpu;

namespace RPF.Platform.Tests;

/// <summary>Draws the same window on the CPU and on the GPU and compares the frames the host presents.</summary>
public sealed class GpuRenderingParityTests
{
    /// <summary>The frame width in pixels.</summary>
    private const int Width = 160;

    /// <summary>The frame height in pixels.</summary>
    private const int Height = 96;

    /// <summary>The bytes per BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The offset of the green channel in a BGRA pixel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red channel in a BGRA pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>The per-channel difference that still counts as the same pixel; antialiased edges differ slightly between rasterizers.</summary>
    private const int ChannelTolerance = 6;

    /// <summary>The share of pixels that may exceed the tolerance, which covers shape edges.</summary>
    private const double AllowedMismatchShare = 0.02;

    /// <summary>The width of the rounded block.</summary>
    private const double BlockWidth = 80;

    /// <summary>The height of the rounded block.</summary>
    private const double BlockHeight = 40;

    /// <summary>The width of the gradient block.</summary>
    private const double GradientWidth = 60;

    /// <summary>The height of the gradient block.</summary>
    private const double GradientHeight = 30;

    /// <summary>The distance of both blocks from the window edge.</summary>
    private const double Inset = 10;

    /// <summary>The corner radius of the rounded block.</summary>
    private const double Radius = 8;

    /// <summary>The method that draws one frame into the presented bitmap.</summary>
    private static readonly MethodInfo PresentMethod = typeof(PlatformWpfWindow).GetMethod("Present", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Shapes, a gradient and nested layout draw nearly the same pixels on both rasterizers.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GpuAndCpuFramesMatchWithinTolerance()
    {
        using var gpu = GpuContextFactory.TryCreate(false);
        if (gpu is null)
        {
            Skip.Test("No GPU device is available on this machine.");
        }

        var cpuFrame = RenderFrame(null);
        var gpuFrame = RenderFrame(gpu);

        var mismatched = 0;
        for (var offset = 0; offset < cpuFrame.Length; offset += BytesPerPixel)
        {
            if (Differs(cpuFrame, gpuFrame, offset))
            {
                mismatched++;
            }
        }

        var share = (double)mismatched / (Width * Height);
        await Assert.That(share).IsLessThan(AllowedMismatchShare);
    }

    /// <summary>The GPU renders something other than a blank frame.</summary>
    /// <returns>A task that completes when the assertions finish.</returns>
    [Test]
    public async Task GpuFrameIsNotBlank()
    {
        using var gpu = GpuContextFactory.TryCreate(false);
        if (gpu is null)
        {
            Skip.Test("No GPU device is available on this machine.");
        }

        var frame = RenderFrame(gpu);
        var colored = 0;
        for (var offset = 0; offset < frame.Length; offset += BytesPerPixel)
        {
            if (frame[offset] != 0 || frame[offset + GreenOffset] != 0 || frame[offset + RedOffset] != 0)
            {
                colored++;
            }
        }

        await Assert.That(colored).IsGreaterThan(Width * Height / BytesPerPixel);
    }

    /// <summary>Compares one BGRA pixel of two frames.</summary>
    /// <param name="first">The first frame.</param>
    /// <param name="second">The second frame.</param>
    /// <param name="offset">The byte offset of the pixel.</param>
    /// <returns>Whether any channel differs by more than the tolerance.</returns>
    private static bool Differs(byte[] first, byte[] second, int offset)
    {
        for (var channel = 0; channel < BytesPerPixel; channel++)
        {
            if (Math.Abs(first[offset + channel] - second[offset + channel]) > ChannelTolerance)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Builds the layout drawn by both renderers.</summary>
    /// <returns>The root panel.</returns>
    private static Grid BuildScene()
    {
        Border block = new()
        {
            Width = BlockWidth,
            Height = BlockHeight,
            Margin = new(Inset, Inset, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Background = Brushes.SteelBlue,
            CornerRadius = new(Radius),
        };
        Border gradient = new()
        {
            Width = GradientWidth,
            Height = GradientHeight,
            Margin = new(0, 0, Inset, Inset),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Background = new LinearGradientBrush(Colors.Orange, Colors.Crimson, 0),
        };
        Grid grid = new() { Background = Brushes.White };
        _ = grid.Children.Add(block);
        _ = grid.Children.Add(gradient);
        return grid;
    }

    /// <summary>Builds the test window and presents one frame through a host that uses the given GPU context.</summary>
    /// <param name="gpu">The GPU context, or null for CPU rendering.</param>
    /// <returns>The BGRA frame the host presented.</returns>
    private static byte[] RenderFrame(GpuContext? gpu)
    {
        Window window = new() { Width = Width, Height = Height, Content = BuildScene(), Visibility = Visibility.Visible };
        window.Measure(new(Width, Height));
        window.Arrange(new(0, 0, Width, Height));
        FrameCapturingBackend backend = new();
        using PlatformWpfWindow host = new(window, backend, gpu);
        _ = PresentMethod.Invoke(host, [(uint)Width, (uint)Height]);
        return backend.Frame ?? throw new InvalidOperationException("The host presented no frame.");
    }
}
