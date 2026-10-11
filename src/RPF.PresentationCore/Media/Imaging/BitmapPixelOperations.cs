// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Provides pixel-block operations shared by derived bitmap sources.</summary>
internal static class BitmapPixelOperations
{
    /// <summary>The default resolution in dots per inch.</summary>
    internal const double DefaultDpi = 96.0;

    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The tolerance used when classifying orthogonal matrix elements.</summary>
    private const double Tolerance = 1e-4;

    /// <summary>Gets the packed row size.</summary>
    /// <param name="width">The pixel width.</param>
    /// <param name="bitsPerPixel">The storage bits per pixel.</param>
    /// <returns>The row size in bytes.</returns>
    internal static int RowBytes(int width, int bitsPerPixel) => checked(((width * bitsPerPixel) + BitsPerByte - 1) / BitsPerByte);

    /// <summary>Copies a region of a source into a tightly packed buffer.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="region">The region to copy.</param>
    /// <returns>The packed pixel rows.</returns>
    internal static byte[] CopyRegion(BitmapSource source, Int32Rect region)
    {
        var rowBytes = RowBytes(region.Width, source.Format.BitsPerPixel);
        var pixels = new byte[checked(rowBytes * region.Height)];
        source.CopyPixels(region, pixels, rowBytes, 0);
        return pixels;
    }

    /// <summary>Copies a run of bits, leaving every other destination bit unchanged.</summary>
    /// <param name="source">The source row, most significant bit first.</param>
    /// <param name="sourceBit">The first source bit.</param>
    /// <param name="destination">The destination row.</param>
    /// <param name="destinationBit">The first destination bit.</param>
    /// <param name="bitCount">The number of bits.</param>
    internal static void CopyBits(ReadOnlySpan<byte> source, int sourceBit, Span<byte> destination, int destinationBit, int bitCount)
    {
        if (bitCount <= 0)
        {
            return;
        }

        if ((sourceBit | destinationBit | bitCount) % BitsPerByte == 0)
        {
            source.Slice(sourceBit / BitsPerByte, bitCount / BitsPerByte).CopyTo(destination.Slice(destinationBit / BitsPerByte));
            return;
        }

        for (var bit = 0; bit < bitCount; bit++)
        {
            var from = sourceBit + bit;
            var to = destinationBit + bit;
            var mask = (byte)(1 << (BitsPerByte - 1 - (to % BitsPerByte)));
            var value = (source[from / BitsPerByte] >> (BitsPerByte - 1 - (from % BitsPerByte))) & 1;
            destination[to / BitsPerByte] = (byte)(value == 0 ? destination[to / BitsPerByte] & ~mask : destination[to / BitsPerByte] | mask);
        }
    }

    /// <summary>Classifies a transform as a permutation of pixel coordinates.</summary>
    /// <param name="matrix">The transform matrix.</param>
    /// <param name="swapsAxes">Whether width and height are exchanged.</param>
    /// <param name="flipX">Whether the source x axis is reversed in the destination.</param>
    /// <param name="flipY">Whether the source y axis is reversed in the destination.</param>
    /// <returns>Whether the matrix is a supported orthogonal transform.</returns>
    internal static bool TryClassify(Matrix matrix, out bool swapsAxes, out bool flipX, out bool flipY)
    {
        var diagonal = IsDiagonal(matrix);
        swapsAxes = !diagonal && IsAntiDiagonal(matrix);
        flipX = swapsAxes ? matrix.M21 < 0 : diagonal && matrix.M11 < 0;
        flipY = swapsAxes ? matrix.M12 < 0 : diagonal && matrix.M22 < 0;
        return IsZero(matrix.OffsetX) && IsZero(matrix.OffsetY) && (diagonal || swapsAxes);
    }

    /// <summary>Applies an axis permutation to packed pixels.</summary>
    /// <param name="pixels">The packed source rows.</param>
    /// <param name="width">The source width.</param>
    /// <param name="height">The source height.</param>
    /// <param name="bitsPerPixel">The storage bits per pixel.</param>
    /// <param name="swapsAxes">Whether destination x is derived from source y.</param>
    /// <param name="flipX">Whether the destination x axis is reversed.</param>
    /// <param name="flipY">Whether the destination y axis is reversed.</param>
    /// <returns>The packed destination rows.</returns>
    internal static byte[] Permute(byte[] pixels, int width, int height, int bitsPerPixel, bool swapsAxes, bool flipX, bool flipY)
    {
        var destinationWidth = swapsAxes ? height : width;
        var destinationHeight = swapsAxes ? width : height;
        var sourceRow = RowBytes(width, bitsPerPixel);
        var destinationRow = RowBytes(destinationWidth, bitsPerPixel);
        var result = new byte[checked(destinationRow * destinationHeight)];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var dx = Mirror(swapsAxes ? y : x, destinationWidth, flipX);
                var dy = Mirror(swapsAxes ? x : y, destinationHeight, flipY);
                CopyPixel(pixels, (y * sourceRow, x), result, (dy * destinationRow, dx), bitsPerPixel);
            }
        }

        return result;
    }

    /// <summary>Copies a single pixel between packed rows.</summary>
    /// <param name="source">The source buffer.</param>
    /// <param name="sourceAt">The source row offset and pixel column.</param>
    /// <param name="destination">The destination buffer.</param>
    /// <param name="destinationAt">The destination row offset and pixel column.</param>
    /// <param name="bitsPerPixel">The storage bits per pixel.</param>
    private static void CopyPixel(byte[] source, (int Row, int Column) sourceAt, byte[] destination, (int Row, int Column) destinationAt, int bitsPerPixel)
    {
        if (bitsPerPixel >= BitsPerByte)
        {
            var bytes = bitsPerPixel / BitsPerByte;
            Buffer.BlockCopy(source, sourceAt.Row + (sourceAt.Column * bytes), destination, destinationAt.Row + (destinationAt.Column * bytes), bytes);
            return;
        }

        var mask = (1 << bitsPerPixel) - 1;
        var sourceBit = sourceAt.Column * bitsPerPixel;
        var shiftIn = BitsPerByte - bitsPerPixel - (sourceBit % BitsPerByte);
        var value = (source[sourceAt.Row + (sourceBit / BitsPerByte)] >> shiftIn) & mask;
        var destinationBit = destinationAt.Column * bitsPerPixel;
        var shiftOut = BitsPerByte - bitsPerPixel - (destinationBit % BitsPerByte);
        var index = destinationAt.Row + (destinationBit / BitsPerByte);
        destination[index] = (byte)((destination[index] & ~(mask << shiftOut)) | (value << shiftOut));
    }

    /// <summary>Checks for a pure axis-aligned scale by plus or minus one.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <returns>Whether the matrix is diagonal with unit magnitude.</returns>
    private static bool IsDiagonal(Matrix matrix) => IsUnit(matrix.M11) && IsUnit(matrix.M22) && IsZero(matrix.M12) && IsZero(matrix.M21);

    /// <summary>Checks for a quarter-turn style anti-diagonal matrix.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <returns>Whether the matrix is anti-diagonal with unit magnitude.</returns>
    private static bool IsAntiDiagonal(Matrix matrix) => IsUnit(matrix.M12) && IsUnit(matrix.M21) && IsZero(matrix.M11) && IsZero(matrix.M22);

    /// <summary>Optionally reverses a coordinate.</summary>
    /// <param name="value">The coordinate.</param>
    /// <param name="extent">The axis length.</param>
    /// <param name="flip">Whether to reverse the axis.</param>
    /// <returns>The resulting coordinate.</returns>
    private static int Mirror(int value, int extent, bool flip) => flip ? extent - 1 - value : value;

    /// <summary>Checks whether a coefficient is a unit value.</summary>
    /// <param name="value">The coefficient.</param>
    /// <returns>Whether its magnitude is one.</returns>
    private static bool IsUnit(double value) => Math.Abs(Math.Abs(value) - 1) <= Tolerance;

    /// <summary>Checks whether a coefficient is zero.</summary>
    /// <param name="value">The coefficient.</param>
    /// <returns>Whether it is zero.</returns>
    private static bool IsZero(double value) => Math.Abs(value) <= Tolerance;
}
