// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Converts BGRA pixels to block-padded, level-shifted YCbCr planes.</summary>
internal sealed class JpegPlanes
{
    /// <summary>The block edge length.</summary>
    internal const int BlockSize = 8;

    /// <summary>The number of bytes per BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The number of color components.</summary>
    private const int Components = 3;

    /// <summary>The level shift applied before the transform.</summary>
    private const float Shift = 128F;

    /// <summary>The luma red weight.</summary>
    private const float YR = 0.299F;

    /// <summary>The luma green weight.</summary>
    private const float YG = 0.587F;

    /// <summary>The luma blue weight.</summary>
    private const float YB = 0.114F;

    /// <summary>The Cb red weight.</summary>
    private const float CbR = -0.168736F;

    /// <summary>The Cb green weight.</summary>
    private const float CbG = -0.331264F;

    /// <summary>The shared Cb blue and Cr red weight.</summary>
    private const float Half = 0.5F;

    /// <summary>The Cr green weight.</summary>
    private const float CrG = -0.418688F;

    /// <summary>The Cr blue weight.</summary>
    private const float CrB = -0.081312F;

    /// <summary>The offset of the green channel in a BGRA pixel.</summary>
    private const int GreenOffset = 1;

    /// <summary>The offset of the red channel in a BGRA pixel.</summary>
    private const int RedOffset = 2;

    /// <summary>Initializes a new instance of the <see cref="JpegPlanes"/> class.</summary>
    /// <param name="bgra">The tightly packed BGRA pixels.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    internal JpegPlanes(byte[] bgra, int width, int height)
    {
        Width = ((width + BlockSize - 1) / BlockSize) * BlockSize;
        Height = ((height + BlockSize - 1) / BlockSize) * BlockSize;
        Data = new float[Components][];
        for (var c = 0; c < Components; c++)
        {
            Data[c] = new float[Width * Height];
        }

        Fill(bgra, width, height);
    }

    /// <summary>Gets the padded width.</summary>
    internal int Width { get; }

    /// <summary>Gets the padded height.</summary>
    internal int Height { get; }

    /// <summary>Gets the Y, Cb and Cr planes.</summary>
    internal float[][] Data { get; }

    /// <summary>Fills the padded planes, replicating the last row and column.</summary>
    /// <param name="bgra">The source pixels.</param>
    /// <param name="width">The source width.</param>
    /// <param name="height">The source height.</param>
    private void Fill(byte[] bgra, int width, int height)
    {
        for (var y = 0; y < Height; y++)
        {
            var sourceRow = Math.Min(y, height - 1) * width;
            for (var x = 0; x < Width; x++)
            {
                var offset = (sourceRow + Math.Min(x, width - 1)) * BytesPerPixel;
                var index = (y * Width) + x;
                float b = bgra[offset];
                float g = bgra[offset + GreenOffset];
                float r = bgra[offset + RedOffset];
                Data[0][index] = ((YR * r) + (YG * g) + (YB * b)) - Shift;
                Data[1][index] = (CbR * r) + (CbG * g) + (Half * b);
                Data[2][index] = (Half * r) + (CrG * g) + (CrB * b);
            }
        }
    }
}
