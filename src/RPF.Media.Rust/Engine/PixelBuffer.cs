// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Media.Rust.FFmpeg;

namespace RPF.Media.Rust.Engine;

/// <summary>A decoded picture whose pixels stay valid until every holder (queue, current frame, lease) has released it.</summary>
internal sealed class PixelBuffer
{
    /// <summary>The count of bytes held by live pictures, shared with the session.</summary>
    private readonly ByteCounter _accounting;

    /// <summary>The number of holders.</summary>
    private int _references = 1;

    /// <summary>Initializes a new instance of the <see cref="PixelBuffer"/> class held once by the caller.</summary>
    /// <param name="picture">The decoded picture.</param>
    /// <param name="generation">The source generation.</param>
    /// <param name="sequence">The frame sequence number.</param>
    /// <param name="accounting">The counter of retained bytes.</param>
    internal PixelBuffer(VideoPicture picture, ulong generation, ulong sequence, ByteCounter accounting)
    {
        Bytes = picture.Pixels;
        Width = picture.Width;
        Height = picture.Height;
        Pts = picture.Pts;
        Duration = picture.Duration;
        Generation = generation;
        Sequence = sequence;
        LatePreview = picture.LatePreview;
        _accounting = accounting;
        accounting.Add(Bytes.Length);
    }

    /// <summary>Gets the pinned RGBA pixels.</summary>
    internal byte[] Bytes { get; }

    /// <summary>Gets the width in pixels.</summary>
    internal int Width { get; }

    /// <summary>Gets the height in pixels.</summary>
    internal int Height { get; }

    /// <summary>Gets the presentation time in ticks.</summary>
    internal long Pts { get; }

    /// <summary>Gets the duration in ticks.</summary>
    internal long Duration { get; }

    /// <summary>Gets the source generation.</summary>
    internal ulong Generation { get; }

    /// <summary>Gets the frame sequence number.</summary>
    internal ulong Sequence { get; }

    /// <summary>Gets a value indicating whether this picture is a late preview.</summary>
    internal bool LatePreview { get; }

    /// <summary>Gets the address of the first pixel.</summary>
    internal nint Address => Marshal.UnsafeAddrOfPinnedArrayElement(Bytes, 0);

    /// <summary>Adds a holder.</summary>
    internal void Retain() => _ = Interlocked.Increment(ref _references);

    /// <summary>Removes a holder and returns the bytes to the budget when it was the last.</summary>
    internal void Release()
    {
        if (Interlocked.Decrement(ref _references) != 0)
        {
            return;
        }

        _accounting.Add(-Bytes.Length);
    }
}
