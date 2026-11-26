// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Threading;
using RPF.Presentation;
using RPF.Viewport;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Acquires frames of the software viewport renderer and reads their pixels.</summary>
internal static class SoftwareViewportFrames
{
    /// <summary>The largest channel value.</summary>
    internal const int Full = 255;

    /// <summary>The bytes of one pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The offset of the green channel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red channel.</summary>
    private const int RedOffset = 2;

    /// <summary>The offset of the alpha channel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The allowed rounding difference of a channel.</summary>
    private const int Tolerance = 3;

    /// <summary>The number of milliseconds to wait for a frame.</summary>
    private const int TimeoutMilliseconds = 10_000;

    /// <summary>Acquires a completed frame, delivering owner-thread notifications while it waits.</summary>
    /// <param name="provider">The frame provider.</param>
    /// <param name="source">The scene source.</param>
    /// <param name="differentSequence">A sequence number that the frame must not have.</param>
    /// <returns>The frame.</returns>
    internal static IViewportFrameLease Frame(SoftwareViewportProvider provider, ViewportSceneSource source, ulong differentSequence = 0)
    {
        var deadline = Environment.TickCount64 + TimeoutMilliseconds;
        while (Environment.TickCount64 < deadline)
        {
            var candidate = provider.AcquireFrame(source, 1, 1);
            if (candidate is not null && candidate.Sequence != differentSequence)
            {
                return candidate;
            }

            candidate?.Dispose();
            Dispatcher.CurrentDispatcher.Pump();
            Thread.Sleep(1);
        }

        throw new TimeoutException("The software viewport did not complete a frame.");
    }

    /// <summary>Reads one pixel of a frame.</summary>
    /// <param name="frame">The frame.</param>
    /// <param name="column">The column.</param>
    /// <param name="row">The row.</param>
    /// <returns>The channels of the pixel.</returns>
    internal static (byte Blue, byte Green, byte Red, byte Alpha) Pixel(IViewportFrameLease frame, int column, int row)
    {
        var offset = (row * frame.RowBytes) + (column * BytesPerPixel);
        return (
            Marshal.ReadByte(frame.PixelAddress, offset),
            Marshal.ReadByte(frame.PixelAddress, offset + GreenOffset),
            Marshal.ReadByte(frame.PixelAddress, offset + RedOffset),
            Marshal.ReadByte(frame.PixelAddress, offset + AlphaOffset));
    }

    /// <summary>Checks that the channels of a pixel match within the rounding tolerance.</summary>
    /// <param name="pixel">The pixel.</param>
    /// <param name="red">The expected red channel.</param>
    /// <param name="green">The expected green channel.</param>
    /// <param name="blue">The expected blue channel.</param>
    /// <param name="alpha">The expected alpha channel.</param>
    internal static void AssertChannels((byte Blue, byte Green, byte Red, byte Alpha) pixel, int red, int green, int blue, int alpha)
    {
        if (Math.Abs(pixel.Red - red) <= Tolerance && Math.Abs(pixel.Green - green) <= Tolerance
            && Math.Abs(pixel.Blue - blue) <= Tolerance && Math.Abs(pixel.Alpha - alpha) <= Tolerance)
        {
            return;
        }

        throw new InvalidOperationException($"Expected rgba({red}, {green}, {blue}, {alpha}) but found rgba({pixel.Red}, {pixel.Green}, {pixel.Blue}, {pixel.Alpha}).");
    }
}
