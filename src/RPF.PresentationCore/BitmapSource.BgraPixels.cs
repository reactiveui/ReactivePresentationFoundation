// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <content>Keeps the straight-alpha BGRA pixels that rendering and PNG encoding read.</content>
public partial class BitmapSource
{
    /// <summary>
    /// Holds the straight-alpha BGRA pixels of a snapshot. Pixels stored in another format are converted on first use, so a snapshot that
    /// is never rendered or encoded as PNG keeps only its native pixels; snapshots that share native pixels share this holder and the conversion.
    /// </summary>
    private sealed class BgraPixels
    {
        /// <summary>The native pixels to convert, or null when the BGRA pixels were given.</summary>
        private readonly byte[]? _source;

        /// <summary>The format of <see cref="_source"/>.</summary>
        private readonly PixelFormat _format;

        /// <summary>The ARGB colors of an indexed source, or null.</summary>
        private readonly uint[]? _palette;

        /// <summary>The width in pixels.</summary>
        private readonly int _width;

        /// <summary>The height in pixels.</summary>
        private readonly int _height;

        /// <summary>The BGRA pixels once given or converted.</summary>
        private byte[]? _pixels;

        /// <summary>Initializes a new instance of the <see cref="BgraPixels"/> class with BGRA pixels.</summary>
        /// <param name="pixels">The tightly packed BGRA pixels.</param>
        private BgraPixels(byte[] pixels) => _pixels = pixels;

        /// <summary>Initializes a new instance of the <see cref="BgraPixels"/> class that converts native pixels on first use.</summary>
        /// <param name="source">The tightly packed native pixels, which must not change.</param>
        /// <param name="format">The native format.</param>
        /// <param name="palette">The ARGB colors of an indexed format, or null.</param>
        /// <param name="width">The width in pixels.</param>
        /// <param name="height">The height in pixels.</param>
        private BgraPixels(byte[] source, PixelFormat format, uint[]? palette, int width, int height)
        {
            _source = source;
            _format = format;
            _palette = palette;
            _width = width;
            _height = height;
        }

        /// <summary>Gets the BGRA pixels, converting the native pixels the first time.</summary>
        internal byte[] Pixels => Volatile.Read(ref _pixels) ?? Convert();

        /// <summary>Wraps BGRA pixels.</summary>
        /// <param name="pixels">The tightly packed BGRA pixels, which must not change.</param>
        /// <returns>The holder.</returns>
        internal static BgraPixels FromBgra(byte[] pixels) => new(pixels);

        /// <summary>Wraps native pixels, sharing them when they are BGRA32 and converting them on first use otherwise.</summary>
        /// <param name="native">The tightly packed native pixels, which must not change.</param>
        /// <param name="format">The native format.</param>
        /// <param name="palette">The palette of an indexed format, or null.</param>
        /// <param name="width">The width in pixels.</param>
        /// <param name="height">The height in pixels.</param>
        /// <returns>The holder.</returns>
        internal static BgraPixels FromNative(byte[] native, PixelFormat format, BitmapPalette? palette, int width, int height)
        {
            if (format == PixelFormats.Bgra32)
            {
                return new(native);
            }

            return new(native, format, palette is not null && IsIndexed(format) ? PaletteColors(palette) : null, width, height);
        }

        /// <summary>Converts the native pixels; concurrent readers may both convert, and all of them see the first result.</summary>
        /// <returns>The BGRA pixels.</returns>
        private byte[] Convert()
        {
            var source = _source!;
            var converted = _palette is { } colors
                ? RawBitmapConversion.IndexedToBgra(source, _width, _height, RawBitsPerPixel(_format), colors)
                : RawBitmapConversion.ToBgra(source, _format, _width);
            return Interlocked.CompareExchange(ref _pixels, converted, null) ?? converted;
        }
    }
}
