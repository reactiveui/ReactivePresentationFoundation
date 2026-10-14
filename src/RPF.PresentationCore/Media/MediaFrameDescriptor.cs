// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media;

/// <summary>Version-one CPU pixels are RGBA8888, straight alpha, top-down, normalized SDR sRGB.</summary>
/// <param name="SourceGeneration">The publishing source identity.</param>
/// <param name="Sequence">The source-local frame sequence.</param>
/// <param name="PresentationTime">The presentation timestamp.</param>
/// <param name="Duration">The frame duration, when known.</param>
/// <param name="Width">Pixel width.</param>
/// <param name="Height">Pixel height.</param>
/// <param name="RowBytes">Stride including padding.</param>
/// <param name="ByteLength">Accessible allocation length.</param>
public readonly record struct MediaFrameDescriptor(ulong SourceGeneration, ulong Sequence, TimeSpan PresentationTime, TimeSpan? Duration, int Width, int Height, long RowBytes, long ByteLength)
{
    /// <summary>The RGBA8888 bytes per pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>Checks dimensions, stride, arithmetic and retained-byte budget before accessing pixels.</summary>
    /// <param name="maximumBytes">The negotiated retained allocation limit.</param>
    public void Validate(long maximumBytes)
    {
        if (SourceGeneration == 0 || Width <= 0 || Height <= 0 || RowBytes < checked((long)Width * BytesPerPixel) || ByteLength < 0 || ByteLength > maximumBytes || Duration < TimeSpan.Zero)
        {
            throw new InvalidDataException("The provider returned an invalid CPU frame descriptor.");
        }

        var required = checked((RowBytes * (Height - 1)) + ((long)Width * BytesPerPixel));
        if (required <= ByteLength && ByteLength <= nint.MaxValue)
        {
            return;
        }

        throw new InvalidDataException("The frame allocation is shorter than its pixel rows or exceeds the process address space.");
    }
}
