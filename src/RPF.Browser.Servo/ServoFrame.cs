// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>An owned snapshot of tightly packed RGBA8888 pixels.</summary>
public sealed class ServoFrame
{
    /// <summary>Stores the owned pixels.</summary>
    private readonly byte[] _pixels;

    /// <summary>Initializes a new instance of the <see cref="ServoFrame"/> class.</summary>
    /// <param name="width">The pixel width.</param>
    /// <param name="height">The pixel height.</param>
    /// <param name="sequence">The native sequence.</param>
    /// <param name="pixels">The transferred pixel buffer.</param>
    internal ServoFrame(int width, int height, uint sequence, byte[] pixels)
    {
        Width = width;
        Height = height;
        Sequence = sequence;
        _pixels = pixels;
    }

    /// <summary>Gets the pixel width.</summary>
    public int Width { get; }

    /// <summary>Gets the pixel height.</summary>
    public int Height { get; }

    /// <summary>Gets the native sequence.</summary>
    public uint Sequence { get; }

    /// <summary>Gets the number of pixel bytes.</summary>
    public int ByteLength => _pixels.Length;

    /// <summary>Copies the snapshot into a caller-owned buffer.</summary>
    /// <param name="destination">The destination, with capacity for all pixel bytes.</param>
    public void CopyPixels(Span<byte> destination) => _pixels.AsSpan().CopyTo(destination);

    /// <summary>Creates an independently owned presentation bitmap from the frame pixels.</summary>
    /// <returns>The presentation bitmap.</returns>
    internal RPF.Presentation.RgbaBitmapSource CreateBitmapSource() => new(Width, Height, _pixels);
}
