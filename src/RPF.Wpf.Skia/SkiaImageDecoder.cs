// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Wpf.Skia;

/// <summary>Decodes PNG, JPEG, BMP, and GIF snapshots. Animated images display their first frame.</summary>
public sealed class SkiaImageDecoder : IImageDecoder, IPngImageEncoder, IUnmanagedColorImageDecoder
{
    /// <summary>The maximum encoded image payload size.</summary>
    private const int MaximumBytes = 32 * 1024 * 1024;

    /// <summary>The largest decoded image dimension.</summary>
    private const int MaximumDimension = 32_768;

    /// <summary>The maximum decoded image area.</summary>
    private const long MaximumPixelCount = 67_108_864;

    /// <summary>The requested PNG encoder quality.</summary>
    private const int PngQuality = 100;

    /// <summary>The number of bytes in a BGRA pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The error for an unreadable image header.</summary>
    private const string HeaderDecodeError = "The bitmap data cannot be decoded.";

    /// <summary>The error for unreadable image pixels.</summary>
    private const string PixelDecodeError = "The bitmap pixels cannot be decoded.";

    /// <inheritdoc/>
    public byte[] DecodeBgra32(ReadOnlySpan<byte> encodedBytes, out int width, out int height)
    {
        ValidatePayload(encodedBytes);
        using var source = new SKMemoryStream(encodedBytes.ToArray());
        using var codec = SKCodec.Create(source, out var result);
        if (result != SKCodecResult.Success)
        {
            throw new FormatException(HeaderDecodeError);
        }

        ValidateCodec(codec);
        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
        var pixels = new byte[checked(info.Width * info.Height * BytesPerPixel)];
        if (codec.GetPixels(info, pixels) != SKCodecResult.Success)
        {
            throw new FormatException(PixelDecodeError);
        }

        width = info.Width;
        height = info.Height;
        return pixels;
    }

    /// <inheritdoc/>
    public System.Windows.Media.Imaging.BitmapSource Decode(ReadOnlySpan<byte> encodedBytes)
    {
        ValidatePayload(encodedBytes);
        using var source = new SKMemoryStream(encodedBytes.ToArray());
        using var codec = SKCodec.Create(source, out var result);
        if (result != SKCodecResult.Success)
        {
            throw new FormatException(HeaderDecodeError);
        }

        ValidateCodec(codec);

        using var bitmap = SKBitmap.Decode(codec) ?? throw new FormatException(PixelDecodeError);
        var (dpiX, dpiY) = ReadResolution(encodedBytes, codec.EncodedFormat);
        return new(encodedBytes, bitmap.Width, bitmap.Height, dpiX, dpiY);
    }

    /// <inheritdoc/>
    public byte[] EncodePng(ReadOnlySpan<byte> encodedBytes)
    {
        ValidatePayload(encodedBytes);
        using var source = new SKMemoryStream(encodedBytes.ToArray());
        using var codec = SKCodec.Create(source, out var result);
        if (result != SKCodecResult.Success)
        {
            throw new FormatException(HeaderDecodeError);
        }

        ValidateCodec(codec);

        // A fresh codec has no prior frame; decoding it snapshots GIF frame zero.
        using var bitmap = SKBitmap.Decode(codec) ?? throw new FormatException(PixelDecodeError);
        if (codec.EncodedFormat == SKEncodedImageFormat.Png)
        {
            return encodedBytes.ToArray();
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, PngQuality)
            ?? throw new FormatException("The bitmap pixels cannot be encoded as PNG.");
        if (png.Size > MaximumBytes)
        {
            throw new FormatException("The encoded PNG exceeds the payload limit.");
        }

        return png.ToArray();
    }

    /// <summary>Rejects oversized payloads before allocating native image storage.</summary>
    /// <param name="bytes">The source encoded image.</param>
    private static void ValidatePayload(ReadOnlySpan<byte> bytes)
    {
        if (!bytes.IsEmpty && bytes.Length <= MaximumBytes)
        {
            return;
        }

        throw new FormatException("The bitmap payload exceeds the limit or is empty.");
    }

    /// <summary>Reads BMP pixels-per-meter metadata using the WPF decoder's single-precision conversion.</summary>
    /// <param name="bytes">The validated encoded image.</param>
    /// <param name="format">The decoded container format.</param>
    /// <returns>The horizontal and vertical DPI.</returns>
    private static (double X, double Y) ReadResolution(ReadOnlySpan<byte> bytes, SKEncodedImageFormat format)
    {
        const double DefaultDpi = 96;
        const int HeaderSizeOffset = 14;
        const int MinimumInfoHeaderSize = 40;
        const int HorizontalOffset = 38;
        const int VerticalOffset = 42;
        const int RequiredBytes = VerticalOffset + sizeof(int);
        const float InchesPerMeter = 0.0254F;
        if (format != SKEncodedImageFormat.Bmp || bytes.Length < RequiredBytes ||
            BinaryPrimitives.ReadUInt32LittleEndian(bytes[HeaderSizeOffset..]) < MinimumInfoHeaderSize)
        {
            return (DefaultDpi, DefaultDpi);
        }

        int x = BinaryPrimitives.ReadInt32LittleEndian(bytes[HorizontalOffset..]);
        int y = BinaryPrimitives.ReadInt32LittleEndian(bytes[VerticalOffset..]);
        return x > 0 && y > 0 ? (x * InchesPerMeter, y * InchesPerMeter) : (DefaultDpi, DefaultDpi);
    }

    /// <summary>Rejects unsupported formats and dimensions before decoding pixels.</summary>
    /// <param name="codec">The image header codec.</param>
    private static void ValidateCodec(SKCodec codec)
    {
        if (codec.EncodedFormat is not (SKEncodedImageFormat.Png or SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Bmp or SKEncodedImageFormat.Gif))
        {
            throw new NotSupportedException("Only PNG, JPEG, BMP, and GIF bitmaps are supported.");
        }

        var info = codec.Info;
        if (info.Width > 0 && info.Height > 0 && info.Width <= MaximumDimension
            && info.Height <= MaximumDimension && (long)info.Width * info.Height <= MaximumPixelCount)
        {
            return;
        }

        throw new FormatException("The bitmap dimensions exceed the limit.");
    }
}
