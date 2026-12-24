// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Imaging;

namespace RPF.Wpf.Skia;

/// <summary>Decodes PNG, JPEG, BMP, GIF, ICO and supported uncompressed TIFF snapshots.</summary>
public sealed class SkiaImageDecoder : IImageFrameHeaderDecoder, IImageFrameThumbnailDecoder, IImageContainerOnLoadValidator, IPngImageEncoder, IUnmanagedColorImageDecoder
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
    public void ValidateOnLoad(ReadOnlySpan<byte> encodedBytes) => JpegThumbnailDecoder.ValidateOnLoad(encodedBytes);

    /// <inheritdoc/>
    public bool TryReadFirstFrameSize(ReadOnlySpan<byte> encodedBytes, out int pixelWidth, out int pixelHeight)
    {
        pixelWidth = 0;
        pixelHeight = 0;
        return encodedBytes.Length <= MaximumBytes && IcoFrameDecoder.IsIco(encodedBytes) && IcoFrameDecoder.TryReadFirstFrameSize(encodedBytes, out pixelWidth, out pixelHeight);
    }

    /// <inheritdoc/>
    public byte[] DecodeBgra32(ReadOnlySpan<byte> encodedBytes, out int width, out int height)
    {
        ValidatePayload(encodedBytes);
        if (IcoFrameDecoder.IsIco(encodedBytes) || TiffFrameDecoder.IsTiff(encodedBytes))
        {
            var decodedFrame = IcoFrameDecoder.IsIco(encodedBytes) ? IcoFrameDecoder.DecodeFrames(encodedBytes)[0] : TiffFrameDecoder.DecodeFrames(encodedBytes)[0];
            if (decodedFrame.Format != PixelFormats.Bgra32 && decodedFrame.Format != PixelFormats.Pbgra32)
            {
                decodedFrame = new FormatConvertedBitmap(decodedFrame, PixelFormats.Bgra32, null, 0);
            }

            width = decodedFrame.PixelWidth;
            height = decodedFrame.PixelHeight;
            int stride = checked(width * BytesPerPixel);
            byte[] resultPixels = new byte[checked(stride * height)];
            decodedFrame.CopyPixels(resultPixels, stride, 0);
            return resultPixels;
        }

        using var source = new SKMemoryStream(encodedBytes.ToArray());
        using var codec = SKCodec.Create(source, out var result);
        if (result != SKCodecResult.Success)
        {
            throw new FormatException(HeaderDecodeError);
        }

        ValidateCodec(codec);
        if (codec.EncodedFormat == SKEncodedImageFormat.Gif && GifIndexedFrame.TryDecode(encodedBytes, out var frame))
        {
            width = frame!.Width;
            height = frame.Height;
            return GetGifBgraPixels(frame);
        }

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
    public IReadOnlyList<BitmapSource> DecodeFrames(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options)
    {
        ValidatePayload(encodedBytes);
        if (IcoFrameDecoder.IsIco(encodedBytes))
        {
            return IcoFrameDecoder.DecodeFrames(encodedBytes);
        }

        if (TiffFrameDecoder.IsTiff(encodedBytes))
        {
            return TiffFrameDecoder.DecodeFrames(encodedBytes, options);
        }

        using var source = new SKMemoryStream(encodedBytes.ToArray());
        using var codec = SKCodec.Create(source, out var result);
        if (result != SKCodecResult.Success)
        {
            throw new FormatException(HeaderDecodeError);
        }

        ValidateCodec(codec);
        if (codec.EncodedFormat != SKEncodedImageFormat.Gif)
        {
            if (codec.FrameCount > 1)
            {
                throw new NotSupportedException("Multiple frames are currently supported only for GIF containers.");
            }

            var single = DecodeNonIcon(codec, encodedBytes, options);
            single.Freeze();
            return [single];
        }

        if (!GifIndexedFrame.TryDecodeAll(encodedBytes, out var frames))
        {
            throw new FormatException(PixelDecodeError);
        }

        var (dpiX, dpiY) = BitmapResolutionReader.Read(encodedBytes, codec.EncodedFormat);
        var snapshots = new BitmapSource[frames.Length];
        for (int i = 0; i < frames.Length; i++)
        {
            var frame = frames[i];
            var snapshot = BitmapSource.Create(frame.Width, frame.Height, dpiX, dpiY, PixelFormats.Indexed8, new(frame.Colors), frame.Pixels, frame.Width);
            snapshot.Freeze();
            snapshots[i] = snapshot;
        }

        return snapshots;
    }

    /// <inheritdoc/>
    public BitmapSource? DecodeFrameThumbnail(ReadOnlySpan<byte> encodedBytes, int frameIndex, BitmapSource frame, BitmapCreateOptions options)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ValidatePayload(encodedBytes);
        if (IcoFrameDecoder.IsIco(encodedBytes))
        {
            return IcoFrameDecoder.DecodeThumbnail(encodedBytes, frameIndex, frame);
        }

        return TiffFrameDecoder.IsTiff(encodedBytes)
            ? TiffFrameDecoder.DecodeThumbnail(encodedBytes, frameIndex)
            : JpegThumbnailDecoder.Decode(encodedBytes, frameIndex);
    }

    /// <inheritdoc/>
    public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes) => Decode(encodedBytes, BitmapCreateOptions.None);

    /// <inheritdoc/>
    public BitmapSource Decode(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options)
    {
        ValidatePayload(encodedBytes);
        if (IcoFrameDecoder.IsIco(encodedBytes))
        {
            var first = IcoFrameDecoder.DecodeFrames(encodedBytes)[0];
            return RPF.Presentation.BitmapSourceHost.CreateEncodedSnapshot(encodedBytes, first);
        }

        return TiffFrameDecoder.IsTiff(encodedBytes) ? TiffFrameDecoder.DecodeFrames(encodedBytes, options)[0] : DecodeNonIcon(encodedBytes, options);
    }

    /// <inheritdoc/>
    public byte[] EncodePng(ReadOnlySpan<byte> encodedBytes)
    {
        ValidatePayload(encodedBytes);
        if (IcoFrameDecoder.IsIco(encodedBytes) || TiffFrameDecoder.IsTiff(encodedBytes))
        {
            byte[] pixels = DecodeBgra32(encodedBytes, out int width, out int height);
            using var first = new SKBitmap(new SKImageInfo(width, height, SKColorType.Bgra8888, SKAlphaType.Unpremul));
            pixels.CopyTo(first.GetPixelSpan());
            return EncodeBitmapPng(first);
        }

        using var source = new SKMemoryStream(encodedBytes.ToArray());
        using var codec = SKCodec.Create(source, out var result);
        if (result != SKCodecResult.Success)
        {
            throw new FormatException(HeaderDecodeError);
        }

        ValidateCodec(codec);

        if (codec.EncodedFormat == SKEncodedImageFormat.Gif && GifIndexedFrame.TryDecode(encodedBytes, out var frame))
        {
            var info = new SKImageInfo(frame!.Width, frame.Height, SKColorType.Bgra8888, SKAlphaType.Unpremul);
            using var imageBitmap = new SKBitmap(info);
            GetGifBgraPixels(frame).CopyTo(imageBitmap.GetPixelSpan());
            return EncodeBitmapPng(imageBitmap);
        }

        // A fresh codec has no prior frame; decoding it snapshots GIF frame zero.
        using var bitmap = SKBitmap.Decode(codec) ?? throw new FormatException(PixelDecodeError);
        return codec.EncodedFormat == SKEncodedImageFormat.Png ? encodedBytes.ToArray() : EncodeBitmapPng(bitmap);
    }

    /// <summary>Encodes a native bitmap as a bounded PNG payload.</summary>
    /// <param name="bitmap">The decoded pixels.</param>
    /// <returns>The encoded image.</returns>
    private static byte[] EncodeBitmapPng(SKBitmap bitmap)
    {
        using var image = SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SKEncodedImageFormat.Png, PngQuality)
            ?? throw new FormatException("The bitmap pixels cannot be encoded as PNG.");
        if (png.Size > MaximumBytes)
        {
            throw new FormatException("The encoded PNG exceeds the payload limit.");
        }

        return png.ToArray();
    }

    /// <summary>Expands indexed GIF pixels to straight-alpha BGRA, including transparent RGB.</summary>
    /// <param name="frame">The decoded image rectangle.</param>
    /// <returns>The expanded pixels.</returns>
    private static byte[] GetGifBgraPixels(GifIndexedFrame frame)
    {
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        var pixels = new byte[checked(frame.Pixels.Length * BytesPerPixel)];
        for (int i = 0; i < frame.Pixels.Length; i++)
        {
            Color color = frame.Colors[frame.Pixels[i]];
            int offset = i * BytesPerPixel;
            pixels[offset] = color.B;
            pixels[offset + 1] = color.G;
            pixels[offset + RedOffset] = color.R;
            pixels[offset + AlphaOffset] = color.A;
        }

        return pixels;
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

    /// <summary>Retains JPEG pixels in the requested WIC layout.</summary>
    /// <param name="codec">The validated JPEG codec.</param>
    /// <param name="encodedBytes">The encoded image.</param>
    /// <param name="options">The requested pixel format policy.</param>
    /// <param name="dpiX">The horizontal resolution.</param>
    /// <param name="dpiY">The vertical resolution.</param>
    /// <returns>The decoded snapshot.</returns>
    private static BitmapSource DecodeJpeg(SKCodec codec, ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options, double dpiX, double dpiY)
    {
        bool gray = codec.Info.ColorType == SKColorType.Gray8;
        var info = new SKImageInfo(codec.Info.Width, codec.Info.Height, gray ? SKColorType.Gray8 : SKColorType.Bgra8888, SKAlphaType.Opaque);
        var pixels = new byte[checked(info.RowBytes * info.Height)];
        if (codec.GetPixels(info, pixels) != SKCodecResult.Success)
        {
            throw new FormatException(PixelDecodeError);
        }

        var layout = gray ? PixelFormats.Gray8 : PixelFormats.Bgr32;
        int rowBytes = info.RowBytes;
        if (!gray && (options & BitmapCreateOptions.PreservePixelFormat) != 0)
        {
            const int ColorBytes = 3;
            layout = PixelFormats.Bgr24;
            rowBytes = info.Width * ColorBytes;
            for (int src = 0, dst = 0; src < pixels.Length; src += BytesPerPixel, dst += ColorBytes)
            {
                pixels.AsSpan(src, ColorBytes).CopyTo(pixels.AsSpan(dst));
            }
        }

        var jpeg = BitmapSource.Create(info.Width, info.Height, dpiX, dpiY, layout, null, pixels, rowBytes);
        return RPF.Presentation.BitmapSourceHost.CreateEncodedSnapshot(encodedBytes, jpeg);
    }

    /// <summary>Decodes an image in one of the existing non-icon formats.</summary>
    /// <param name="encodedBytes">The encoded image data.</param>
    /// <param name="options">The bitmap creation options.</param>
    /// <returns>The decoded snapshot.</returns>
    private BitmapSource DecodeNonIcon(ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options)
    {
        using var source = new SKMemoryStream(encodedBytes.ToArray());
        using var codec = SKCodec.Create(source, out var result);
        if (result != SKCodecResult.Success)
        {
            throw new FormatException(HeaderDecodeError);
        }

        ValidateCodec(codec);
        return DecodeNonIcon(codec, encodedBytes, options);
    }

    /// <summary>Decodes a snapshot from its validated codec.</summary>
    /// <param name="codec">The already opened codec.</param>
    /// <param name="encodedBytes">The encoded image data.</param>
    /// <param name="options">The bitmap creation options.</param>
    /// <returns>The decoded snapshot.</returns>
    private BitmapSource DecodeNonIcon(SKCodec codec, ReadOnlySpan<byte> encodedBytes, BitmapCreateOptions options)
    {
        if (codec.EncodedFormat == SKEncodedImageFormat.Gif && GifIndexedFrame.TryDecode(encodedBytes, out var frame))
        {
            var (gifDpiX, gifDpiY) = BitmapResolutionReader.Read(encodedBytes, codec.EncodedFormat);
            var pixels = BitmapSource.Create(
                frame!.Width,
                frame.Height,
                gifDpiX,
                gifDpiY,
                PixelFormats.Indexed8,
                new(frame.Colors),
                frame.Pixels,
                frame.Width);
            return RPF.Presentation.BitmapSourceHost.CreateEncodedSnapshot(encodedBytes, pixels);
        }

        var (dpiX, dpiY) = BitmapResolutionReader.Read(encodedBytes, codec.EncodedFormat);
        if (codec.EncodedFormat == SKEncodedImageFormat.Jpeg)
        {
            return DecodeJpeg(codec, encodedBytes, options, dpiX, dpiY);
        }

        using var bitmap = SKBitmap.Decode(codec) ?? throw new FormatException(PixelDecodeError);
        if (GrayKeyPng.TryGetKey(encodedBytes, out int depth, out int key))
        {
            var resultBitmap = RPF.Presentation.BitmapSourceHost.CreateEncoded(encodedBytes, bitmap.Width, bitmap.Height, dpiX, dpiY);
            byte[] pixels = DecodeBgra32(encodedBytes, out _, out _);
            return GrayKeyPng.Create(resultBitmap, encodedBytes, pixels, depth, key);
        }

        if ((options & BitmapCreateOptions.PreservePixelFormat) != 0 &&
            Png16NativePixels.TryDecode(encodedBytes, bitmap.Width, bitmap.Height, out byte[] native, out PixelFormat format))
        {
            const int BitsPerByte = 8;
            int stride = checked(bitmap.Width * (format.BitsPerPixel / BitsPerByte));
            var decoded = BitmapSource.Create(bitmap.Width, bitmap.Height, dpiX, dpiY, format, null, native, stride);
            return RPF.Presentation.BitmapSourceHost.CreateEncodedSnapshot(encodedBytes, decoded);
        }

        if (WideAlphaPng.IsSupported(encodedBytes))
        {
            var resultBitmap = RPF.Presentation.BitmapSourceHost.CreateEncoded(encodedBytes, bitmap.Width, bitmap.Height, dpiX, dpiY);
            if ((options & BitmapCreateOptions.PreservePixelFormat) != 0)
            {
                return resultBitmap;
            }

            byte[] pixels = DecodeBgra32(encodedBytes, out _, out _);
            return WideAlphaPng.Create(resultBitmap, encodedBytes, pixels);
        }

        return RPF.Presentation.BitmapSourceHost.CreateEncodedOnly(encodedBytes, bitmap.Width, bitmap.Height, dpiX, dpiY, this);
    }
}
