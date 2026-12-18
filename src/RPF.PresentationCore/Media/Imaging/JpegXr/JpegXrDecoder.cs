// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers;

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

    /// <summary>Initializes a new instance of the <see cref="JpegXrDecoder"/> class and reads the headers of a file.</summary>
    /// <param name="data">The file.</param>
    /// <exception cref="FileFormatException">The file is invalid.</exception>
    /// <exception cref="NotSupportedException">The pixel format of the file is not supported.</exception>
    internal JpegXrDecoder(byte[] data)
    {
        _data = data;
        _container = JpegXrContainer.Read(data);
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

    /// <summary>Decodes the image in its container pixel format.</summary>
    /// <param name="destination">The buffer that receives the pixels; the samples that the format does not write are left as they are.</param>
    /// <param name="offset">The offset of the first row.</param>
    /// <param name="stride">The distance between two rows, at least <see cref="NativeStride"/>.</param>
    /// <exception cref="FileFormatException">The codestream is invalid.</exception>
    internal void DecodeNative(byte[] destination, int offset, int stride)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentOutOfRangeException.ThrowIfLessThan(stride, NativeStride);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((long)offset + ((long)stride * (_image.Height - 1)) + NativeStride, destination.Length, nameof(destination));
        var format = _container.Format;
        var codestream = OpenImage();
        codestream.Decode(new(codestream, format, destination, offset, stride, false));
        if (_container.HasPlanarAlpha)
        {
            var alpha = OpenAlpha();
            alpha.Decode(new(alpha, format, destination, offset, stride, true));
        }
    }

    /// <summary>Decodes the image to a frozen bitmap in the WPF pixel format.</summary>
    /// <returns>The bitmap.</returns>
    internal BitmapSource ToBitmapSource()
    {
        var stride = Stride;
        var pixels = new byte[checked(stride * _image.Height)];
        var format = _container.Format;
        if (JpegXrPixelConversion.IsDirect(format))
        {
            DecodeNative(pixels, 0, stride);
        }
        else
        {
            Convert(pixels, stride);
        }

        var bitmap = BitmapSource.Create(_image.Width, _image.Height, _container.DpiX, _container.DpiY, Format, null, pixels, stride);
        bitmap.Freeze();
        return bitmap;
    }

    /// <summary>Returns the length of a tightly packed row in a WPF pixel format.</summary>
    /// <param name="width">The width.</param>
    /// <param name="format">The pixel format.</param>
    /// <returns>The length in bytes.</returns>
    private static long TargetRowBytes(int width, PixelFormat format) => ((((long)width) * format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;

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
            DecodeNative(native, 0, nativeStride);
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
