// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;
using System.Diagnostics.CodeAnalysis;

namespace System.Windows.Media.Imaging;

/// <summary>Decodes JPEG XR (HD Photo, Windows Media Photo) files.</summary>
internal sealed class JpegXrDecoder
{
    /// <summary>The number of bits in a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The file.</summary>
    private readonly byte[] _data;

    /// <summary>The file directory.</summary>
    private readonly JpegXrContainer _container;

    /// <summary>The image header of the codestream.</summary>
    private readonly JpegXrImageHeader _image;

    /// <summary>Initializes a new instance of the <see cref="JpegXrDecoder"/> class and reads the headers of the first image of a file.</summary>
    /// <param name="data">The file.</param>
    /// <exception cref="FileFormatException">The file is invalid.</exception>
    /// <exception cref="NotSupportedException">The pixel format of the file is not supported.</exception>
    internal JpegXrDecoder(byte[] data)
        : this(data, JpegXrContainer.Read(data))
    {
    }

    /// <summary>Initializes a new instance of the <see cref="JpegXrDecoder"/> class and reads the headers of one image of a file.</summary>
    /// <param name="data">The file.</param>
    /// <param name="container">The directory of the image.</param>
    /// <exception cref="FileFormatException">The image is invalid.</exception>
    /// <exception cref="NotSupportedException">The pixel format of the image is not supported.</exception>
    private JpegXrDecoder(byte[] data, JpegXrContainer container)
    {
        _data = data;
        _container = container;
        _image = OpenImage().Image;
        if (_container.HasPlanarAlpha)
        {
            var alpha = OpenAlpha().Image;
            if (alpha.Width != _image.Width || alpha.Height != _image.Height || alpha.BitDepth != _image.BitDepth)
            {
                throw JpegXrImageHeader.Invalid();
            }
        }

        if (_image.BitDepth != _container.Format.BitDepth)
        {
            throw JpegXrImageHeader.Invalid();
        }

        var rowBytes = Math.Max(_container.Format.RowSize(_image.Width), TargetRowBytes(_image.Width, Format));
        if (rowBytes * _image.Height > Array.MaxLength)
        {
            throw ImagingFailures.FromHResult(ImagingFailures.ImageSizeOutOfRange);
        }
    }

    /// <summary>Gets the width of the image.</summary>
    internal int Width => _image.Width;

    /// <summary>Gets the height of the image.</summary>
    internal int Height => _image.Height;

    /// <summary>Gets the container pixel format.</summary>
    internal JpegXrNativeFormat NativeFormat => _container.Format;

    /// <summary>Gets the WPF pixel format the image is decoded to.</summary>
    internal PixelFormat Format => JpegXrPixelConversion.Target(_container.Format);

    /// <summary>Gets the length of a tightly packed row in the container pixel format.</summary>
    internal int NativeStride => _container.Format.RowSize(_image.Width);

    /// <summary>Gets the length of a tightly packed row in the WPF pixel format.</summary>
    internal int Stride => (int)TargetRowBytes(_image.Width, Format);

    /// <summary>Decodes a file to a frozen bitmap.</summary>
    /// <param name="data">The file.</param>
    /// <returns>The bitmap.</returns>
    /// <exception cref="FileFormatException">The file is invalid.</exception>
    /// <exception cref="NotSupportedException">The pixel format of the file is not supported.</exception>
    internal static BitmapSource Decode(byte[] data) => new JpegXrDecoder(data).ToBitmapSource();

    /// <summary>Decodes the first image of a JPEG XR file held in caller memory, reading it from a pooled copy.</summary>
    /// <param name="data">The file.</param>
    /// <returns>The frozen bitmap, which keeps no reference to the copy.</returns>
    /// <exception cref="FileFormatException">The file is invalid.</exception>
    /// <exception cref="NotSupportedException">The pixel format is not supported.</exception>
    internal static BitmapSource Decode(ReadOnlySpan<byte> data)
    {
        var copy = ArrayPool<byte>.Shared.Rent(data.Length);
        try
        {
            data.CopyTo(copy);
            return new JpegXrDecoder(copy, JpegXrContainer.Read(copy.AsSpan(0, data.Length))).ToBitmapSource();
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(copy);
        }
    }

    /// <summary>Reads a reduced image associated with a full-size frame.</summary>
    /// <param name="data">The encoded container.</param>
    /// <param name="frameIndex">The index among full-size images.</param>
    /// <returns>The embedded thumbnail when present.</returns>
    internal static BitmapSource? DecodeThumbnail(byte[] data, int frameIndex)
    {
        var containers = JpegXrContainer.ReadAll(data);
        int current = 0;
        for (int i = 1; i < containers.Count; i++)
        {
            if (!containers[i].IsThumbnail)
            {
                current++;
            }
            else if (current == frameIndex && TryOpen(data, containers[i], out var decoder))
            {
                return decoder.ToBitmapSource();
            }
        }

        return null;
    }

    /// <summary>Decodes every image of a file to frozen bitmaps, one for each directory of the container.</summary>
    /// <param name="data">The file.</param>
    /// <returns>The bitmaps in file order; the images after the first end at the first one whose directory or image header is invalid or unsupported.</returns>
    /// <exception cref="FileFormatException">The first image is invalid.</exception>
    /// <exception cref="NotSupportedException">The pixel format of the first image is not supported.</exception>
    internal static BitmapSource[] DecodeFrames(byte[] data)
    {
        var containers = JpegXrContainer.ReadAll(data);
        var decoders = new List<JpegXrDecoder>(containers.Count) { new(data, containers[0]) };
        for (var i = 1; i < containers.Count; i++)
        {
            if (containers[i].IsThumbnail)
            {
                continue;
            }

            if (!TryOpen(data, containers[i], out var decoder))
            {
                break;
            }

            decoders.Add(decoder);
        }

        var frames = new BitmapSource[decoders.Count];
        for (var i = 0; i < frames.Length; i++)
        {
            frames[i] = decoders[i].ToBitmapSource();
        }

        return frames;
    }

    /// <summary>Decodes the image in its container pixel format.</summary>
    /// <param name="destination">The buffer that receives the pixels; the samples that the format does not write are left as they are.</param>
    /// <param name="offset">The offset of the first row.</param>
    /// <param name="stride">The distance between two rows, at least <see cref="NativeStride"/>.</param>
    /// <exception cref="FileFormatException">The codestream is invalid.</exception>
    internal void DecodeNative(byte[] destination, int offset, int stride) => DecodeNative(destination, offset, stride, false);

    /// <summary>Decodes samples with the selected reconstruction.</summary>
    /// <param name="destination">The output buffer.</param>
    /// <param name="offset">The output offset.</param>
    /// <param name="stride">The output stride.</param>
    /// <param name="wpf">Whether to use WPF reconstruction.</param>
    internal void DecodeNative(byte[] destination, int offset, int stride, bool wpf)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentOutOfRangeException.ThrowIfLessThan(stride, NativeStride);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((long)offset + ((long)stride * (_image.Height - 1)) + NativeStride, destination.Length, nameof(destination));
        var format = _container.Format;
        var codestream = OpenImage();
        codestream.Image.WpfTileGeometry = wpf && codestream.Primary.ColorFormat == JpegXrColorFormat.Yuv420;
        codestream.Decode(new(codestream, format, destination, offset, stride, false, wpf));
        if (_container.HasPlanarAlpha)
        {
            var alpha = OpenAlpha();
            alpha.Decode(new(alpha, format, destination, offset, stride, true));
        }
    }

    /// <summary>Decodes the image to a frozen bitmap in the WPF pixel format, turned and flipped as the container says.</summary>
    /// <returns>The bitmap, which owns the decoded pixels.</returns>
    /// <remarks>A turned image swaps its width and height and its horizontal and vertical resolution.</remarks>
    internal BitmapSource ToBitmapSource()
    {
        var stride = Stride;
        var length = checked(stride * _image.Height);
        var orientation = _container.Orientation;
        if (orientation == 0)
        {
            var pixels = new byte[length];
            DecodeTarget(pixels, stride);
            return Freeze(BitmapSource.CreateFromOwnedPixels(pixels, _image.Width, _image.Height, (_container.DpiX, _container.DpiY), Format));
        }

        var stored = ArrayPool<byte>.Shared.Rent(length);
        try
        {
            Array.Clear(stored, 0, length);
            DecodeTarget(stored, stride);
            var rotate = JpegXrOrientation.Rotates(orientation);
            var (width, height) = rotate ? (_image.Height, _image.Width) : (_image.Width, _image.Height);

            // WPF 11 reports the stored horizontal resolution on both axes after a quarter-turn.
            var resolution = (_container.DpiX, rotate ? _container.DpiX : _container.DpiY);
            var format = Format;
            var turnedStride = (int)TargetRowBytes(width, format);
            var turned = new byte[checked(turnedStride * height)];
            JpegXrOrientation.Apply(stored.AsSpan(0, length), stride, (_image.Width, _image.Height), format.BitsPerPixel, orientation, turned, turnedStride);
            return Freeze(BitmapSource.CreateFromOwnedPixels(turned, width, height, resolution, format));
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(stored);
        }
    }

    /// <summary>Returns the length of a tightly packed row in a WPF pixel format.</summary>
    /// <param name="width">The width.</param>
    /// <param name="format">The pixel format.</param>
    /// <returns>The length in bytes.</returns>
    private static long TargetRowBytes(int width, PixelFormat format) => ((((long)width) * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;

    /// <summary>Freezes a bitmap.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The frozen bitmap.</returns>
    private static BitmapSource Freeze(BitmapSource bitmap)
    {
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>Opens a later image of a file, which a reader may skip when it is invalid or unsupported.</summary>
    /// <param name="data">The file.</param>
    /// <param name="container">The directory of the image.</param>
    /// <param name="decoder">The decoder of the image.</param>
    /// <returns><see langword="true"/> when the image headers are valid and supported.</returns>
    private static bool TryOpen(byte[] data, JpegXrContainer container, [NotNullWhen(true)] out JpegXrDecoder? decoder)
    {
        try
        {
            decoder = new(data, container);
            return true;
        }
        catch (Exception exception) when (exception is FileFormatException or NotSupportedException)
        {
            decoder = null;
            return false;
        }
    }

    /// <summary>Decodes the image in its stored orientation and in the WPF pixel format.</summary>
    /// <param name="pixels">The zeroed buffer that receives the pixels.</param>
    /// <param name="stride">The distance between two rows.</param>
    private void DecodeTarget(byte[] pixels, int stride)
    {
        if (JpegXrPixelConversion.IsDirect(_container.Format))
        {
            DecodeNative(pixels, 0, stride, true);
        }
        else
        {
            Convert(pixels, stride);
        }
    }

    /// <summary>Decodes the image into a rented buffer and converts it to the WPF pixel format.</summary>
    /// <param name="pixels">The buffer that receives the converted pixels.</param>
    /// <param name="stride">The distance between two converted rows.</param>
    private void Convert(byte[] pixels, int stride)
    {
        var nativeStride = NativeStride;
        var length = checked(nativeStride * _image.Height);
        var native = ArrayPool<byte>.Shared.Rent(length);
        try
        {
            Array.Clear(native, 0, length);
            DecodeNative(native, 0, nativeStride, true);
            var format = _container.Format;
            var width = _image.Width;
            for (var y = 0; y < _image.Height; y++)
            {
                JpegXrPixelConversion.ConvertRow(format, native.AsSpan(y * nativeStride, nativeStride), pixels.AsSpan(y * stride, stride), width);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(native);
        }
    }

    /// <summary>Opens the codestream of the image.</summary>
    /// <returns>The codestream.</returns>
    private JpegXrCodestream OpenImage() =>
        new(_data, _container.ImageOffset, _container.ImageOffset + _container.ImageByteCount);

    /// <summary>Opens the codestream of the planar alpha samples.</summary>
    /// <returns>The codestream.</returns>
    private JpegXrCodestream OpenAlpha() =>
        new(_data, _container.AlphaOffset, _container.AlphaOffset + _container.AlphaByteCount);
}
