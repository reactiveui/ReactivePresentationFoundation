// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland;

/// <summary>A cursor made of images rather than a shape of the cursor-shape protocol, with the order and time in which the images are shown.</summary>
internal sealed class WaylandCustomCursor
{
    /// <summary>The bytes in one pixel.</summary>
    internal const int BytesPerPixel = 4;

    /// <summary>The offset of the alpha byte in a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The largest alpha value.</summary>
    private const int FullAlpha = 255;

    /// <summary>The number of colour channels.</summary>
    private const int ColorChannels = 3;

    /// <summary>Initializes a new instance of the <see cref="WaylandCustomCursor"/> class.</summary>
    /// <param name="frames">The distinct images.</param>
    /// <param name="sequence">The index into <paramref name="frames"/> that each step shows.</param>
    /// <param name="delaysMilliseconds">The time each step is shown.</param>
    internal WaylandCustomCursor(WaylandCursorFrame[] frames, int[] sequence, int[] delaysMilliseconds)
    {
        ArgumentNullException.ThrowIfNull(frames);
        ArgumentNullException.ThrowIfNull(sequence);
        ArgumentNullException.ThrowIfNull(delaysMilliseconds);
        ArgumentOutOfRangeException.ThrowIfZero(frames.Length);
        ArgumentOutOfRangeException.ThrowIfZero(sequence.Length);
        ArgumentOutOfRangeException.ThrowIfNotEqual(delaysMilliseconds.Length, sequence.Length);
        Frames = frames;
        Sequence = sequence;
        DelaysMilliseconds = delaysMilliseconds;
    }

    /// <summary>Gets the distinct images.</summary>
    internal WaylandCursorFrame[] Frames { get; }

    /// <summary>Gets the index into <see cref="Frames"/> that each step shows.</summary>
    internal int[] Sequence { get; }

    /// <summary>Gets the time each step is shown.</summary>
    internal int[] DelaysMilliseconds { get; }

    /// <summary>Gets whether the cursor has more than one step.</summary>
    internal bool IsAnimated => Sequence.Length > 1;

    /// <summary>Draws an image into a buffer of premultiplied pixels, enlarged by a whole factor.</summary>
    /// <param name="frame">The image.</param>
    /// <param name="scale">The factor, which is the buffer scale of the output.</param>
    /// <param name="destination">The buffer; it holds the width times the scale times the height times the scale pixels.</param>
    internal static void Render(WaylandCursorFrame frame, int scale, Span<byte> destination)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(scale, 1);
        var rowBytes = frame.Width * scale * BytesPerPixel;
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, rowBytes * frame.Height * scale);
        for (var y = 0; y < frame.Height; y++)
        {
            var first = destination.Slice(y * scale * rowBytes, rowBytes);
            for (var x = 0; x < frame.Width; x++)
            {
                var source = ((y * frame.Width) + x) * BytesPerPixel;
                var alpha = frame.Bgra[source + AlphaOffset];
                for (var repeat = 0; repeat < scale; repeat++)
                {
                    var target = first.Slice(((x * scale) + repeat) * BytesPerPixel, BytesPerPixel);
                    for (var channel = 0; channel < ColorChannels; channel++)
                    {
                        target[channel] = (byte)((frame.Bgra[source + channel] * alpha / FullAlpha));
                    }

                    target[AlphaOffset] = alpha;
                }
            }

            for (var repeat = 1; repeat < scale; repeat++)
            {
                first.CopyTo(destination.Slice(((y * scale) + repeat) * rowBytes, rowBytes));
            }
        }
    }
}
