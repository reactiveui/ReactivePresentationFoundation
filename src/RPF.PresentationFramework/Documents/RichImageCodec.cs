// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;

namespace System.Windows.Documents;

/// <summary>Validates bounded embedded PNG snapshots without resolving external image sources.</summary>
internal static class RichImageCodec
{
    /// <summary>The byte length of the PNG file signature.</summary>
    private const int PngSignatureLength = 8;

    /// <summary>The minimum payload length through the first image header chunk.</summary>
    private const int PngHeaderLength = 33;

    /// <summary>The byte offset where the PNG header chunk type begins.</summary>
    private const int IhdrChunkTypeOffset = 12;

    /// <summary>The byte length of a PNG chunk type.</summary>
    private const int PngChunkTypeLength = 4;

    /// <summary>The byte offset where the image width begins in the PNG header.</summary>
    private const int PngWidthOffset = 16;

    /// <summary>The byte offset where the image height begins in the PNG header.</summary>
    private const int PngHeightOffset = 20;

    /// <summary>The byte length of each PNG header dimension value.</summary>
    private const int PngDimensionByteCount = 4;

    /// <summary>The maximum number of pixels allowed in an embedded image.</summary>
    private const long MaximumPixelCount = 67_108_864;

    /// <summary>The largest supported embedded image dimension.</summary>
    private const int MaximumDimension = 32_768;

    /// <summary>The fixed eight-byte PNG file signature.</summary>
    private static readonly byte[] PngSignature = Convert.FromHexString("89504E470D0A1A0A");

    /// <summary>Reads a PNG header into an immutable bitmap snapshot.</summary>
    /// <param name = "bytes">The complete encoded PNG.</param>
    /// <returns>The bitmap snapshot.</returns>
    internal static BitmapSource ReadPng(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length < PngHeaderLength || bytes.Length > RichXamlCodec.MaximumBytes
            || !CryptographicOperations.FixedTimeEquals(bytes[..PngSignatureLength], PngSignature)
            || !bytes.Slice(IhdrChunkTypeOffset, PngChunkTypeLength).SequenceEqual("IHDR"u8))
        {
            throw new FormatException("The embedded image is not a bounded PNG payload.");
        }

        var width = BinaryPrimitives.ReadInt32BigEndian(bytes.Slice(PngWidthOffset, PngDimensionByteCount));
        var height = BinaryPrimitives.ReadInt32BigEndian(bytes.Slice(PngHeightOffset, PngDimensionByteCount));
        if (width <= 0 || height <= 0 || width > MaximumDimension || height > MaximumDimension || (long)width * height > MaximumPixelCount)
        {
            throw new FormatException("The embedded image dimensions exceed the limit.");
        }

        return RPF.Presentation.BitmapSourceHost.CreateEncoded(bytes, width, height);
    }

    /// <summary>Returns validated PNG bytes from a bitmap snapshot.</summary>
    /// <param name = "bitmap">The bitmap snapshot.</param>
    /// <returns>The encoded PNG bytes.</returns>
    internal static byte[] WritePng(BitmapSource bitmap)
    {
        var bytes = bitmap.GetEncodedBytes();
        if (bytes.AsSpan().StartsWith(PngSignature))
        {
            _ = ReadPng(bytes);
            return bytes;
        }

        var encoder = Media.ImageServices.PngEncoder
            ?? throw new NotSupportedException("The rendering host must register a PNG encoder to copy non-PNG images.");
        var png = encoder.EncodePng(bytes);
        _ = ReadPng(png);
        return png;
    }
}
