// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Imaging/BitmapImage.cs.
using RPF.Presentation;

namespace System.Windows.Media.Imaging;

/// <summary>Reads only the header of an image at initialization and decodes its pixels on first use, as the OnDemand and None cache options of WPF do.</summary>
public sealed partial class BitmapImage
{
    /// <summary>The number of bits of a byte.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The source of the encoded bytes until the pixels are first used.</summary>
    private LazyImageSource? _lazy;

    /// <summary>The URI the image is entered under in the image cache, which is dropped again when the decode fails.</summary>
    private Uri? _lazyKey;

    /// <summary>The header that was read when the image was initialized.</summary>
    private ImageHeader? _header;

    /// <summary>Whether only the header has been read so far.</summary>
    private volatile bool _headerOnly;

    /// <summary>The encoded bytes of an image whose cache option is <see cref="BitmapCacheOption.None"/>, which is decoded again for every request.</summary>
    private byte[]? _noCacheBytes;

    /// <summary>The pixel format of the decoded frames of an image whose cache option is <see cref="BitmapCacheOption.None"/>.</summary>
    private PixelFormat _noCacheFormat;

    /// <inheritdoc/>
    internal override bool HeaderKnowsSize => _headerOnly;

    /// <inheritdoc/>
    internal override bool HeaderKnowsDpi => _headerOnly && _header is { HasDpi: true };

    /// <inheritdoc/>
    internal override PixelFormat? GetPixelFormatOverride()
    {
        if (_headerOnly && HeaderFormat() is { } fromHeader)
        {
            return fromHeader;
        }

        EnsureImageCreated();
        return _noCacheBytes is null ? null : _noCacheFormat;
    }

    /// <inheritdoc/>
    internal override bool TryGetFreshPalette(out BitmapPalette? palette)
    {
        EnsureImageCreated();
        palette = _noCacheBytes is { } bytes ? DecodeWithoutCache(bytes).Palette : null;
        return _noCacheBytes is not null;
    }

    /// <inheritdoc/>
    internal override bool HasBgraPixelsCore()
    {
        ReadPreamble();
        EnsureImageCreated();
        return _noCacheBytes is not null || base.HasBgraPixelsCore();
    }

    /// <inheritdoc/>
    internal override void CopyBgraPixelsCore(Span<byte> destination)
    {
        ReadPreamble();
        EnsureImageCreated();
        if (_noCacheBytes is { } bytes)
        {
            ((IBgraBitmapPixels)DecodeWithoutCache(bytes)).CopyBgra32Pixels(destination);
            return;
        }

        base.CopyBgraPixelsCore(destination);
    }

    /// <inheritdoc/>
    internal override byte[]? GetCopyPixelsOverride(Int32Rect region)
    {
        if (_noCacheBytes is not { } bytes)
        {
            return null;
        }

        var frame = DecodeWithoutCache(bytes);
        int rowBytes = ((region.Width * frame.Format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        var rows = new byte[rowBytes * region.Height];
        frame.CopyPixels(region, rows, rowBytes, 0);
        return rows;
    }

    /// <summary>Gives a converted image the encoded bytes of the image it was converted from, so that the original data stays available.</summary>
    /// <param name="converted">The converted image.</param>
    /// <param name="original">The image before the conversion.</param>
    /// <returns>The converted image with the encoded bytes of the original, or <paramref name="converted"/> when there is nothing to keep.</returns>
    private static BitmapSource KeepEncodedBytes(BitmapSource converted, BitmapSource original)
    {
        if (ReferenceEquals(converted, original) || original.EncodedBytesView.Length == 0)
        {
            return converted;
        }

        var result = CreateEncodedSnapshot(original.EncodedBytesView, converted);
        result.Freeze();
        return result;
    }

    /// <summary>Reads the header of the source and, when it is read, keeps the source for the first use of the pixels.</summary>
    /// <param name="source">The encoded bytes, or the stream they are read from.</param>
    /// <param name="key">The URI the image is entered under in the image cache, or null.</param>
    /// <returns>True when the image waits for its first use; false when the container or the header is not one that is read here, so that the caller decodes now.</returns>
    private bool BeginLazy(LazyImageSource source, Uri? key)
    {
        bool usable = false;
        try
        {
            if (source.TryReadHeader(out var header) != ImageHeaderStatus.Ready || header is null)
            {
                usable = true;
                return false;
            }

            var (width, height) = BitmapDecodeTransform.OutputSize(header.Width, header.Height, SourceRect, Rotation, DecodePixelWidth, DecodePixelHeight);
            _header = header;
            _lazy = source;
            _lazyKey = key;
            SetHeaderSnapshot(width, height, header.DpiX, header.DpiY);
            _headerOnly = true;
            _delayPending = true;
            usable = true;
            return true;
        }
        finally
        {
            if (!usable)
            {
                source.Release();
            }
        }
    }

    /// <summary>Opens the bytes of a URI source.</summary>
    /// <param name="uri">The resolved URI.</param>
    /// <param name="lazy">Whether the file may stay open until the pixels are used.</param>
    /// <returns>The source.</returns>
    private LazyImageSource OpenUriSource(Uri uri, bool lazy)
    {
        if (!lazy || (uri.IsAbsoluteUri && !uri.IsFile))
        {
            return LazyImageSource.FromBytes(ReadUriBytes(uri, _xpsOrigin));
        }

        EnsureUriAllowed(uri, _xpsOrigin);
        return LazyImageSource.FromStream(File.OpenRead(uri.IsAbsoluteUri ? uri.LocalPath : uri.OriginalString), true, true);
    }

    /// <summary>Reads the stream or file of an image that waited for its first use and decodes it.</summary>
    /// <param name="lazy">The source.</param>
    private void RealizeLazy(LazyImageSource lazy)
    {
        byte[] bytes = lazy.Take();
        if (_cacheOption == BitmapCacheOption.None)
        {
            RealizeWithoutCache(bytes);
        }
        else
        {
            InstallDecoded(DecodeBytes(bytes), true);
        }

        _lazy = null;
        _headerOnly = false;
        if (_decodeFailure is not null && _lazyKey is { } key)
        {
            ImagingCache.RemoveFromImageCache(key);
        }
    }

    /// <summary>Decodes an image whose cache option is <see cref="BitmapCacheOption.None"/> once, to learn its format and resolution, and keeps only its encoded bytes.</summary>
    /// <param name="bytes">The encoded image.</param>
    private void RealizeWithoutCache(byte[] bytes)
    {
        var frame = ApplyDecodeOptions(DecodeBytes(bytes), out _);
        SetDeferredSnapshot(CreateEncodedHeader(bytes, frame.PixelWidth, frame.PixelHeight, frame.DpiX, frame.DpiY));
        _noCacheFormat = frame.Format;
        _noCacheBytes = bytes;
    }

    /// <summary>Decodes the image again, without keeping the result.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The decoded frame.</returns>
    private BitmapSource DecodeWithoutCache(byte[] bytes)
    {
        lock (_realizationGate)
        {
            return ApplyDecodeOptions(DecodeBytes(bytes), out _);
        }
    }

    /// <summary>Gets the pixel format of the image from its header.</summary>
    /// <returns>The closest rendering format of the format the container reports, or null when the format depends on the decoded pixels.</returns>
    private PixelFormat? HeaderFormat() =>
        _header is { } header && _cacheOption != BitmapCacheOption.None && (_createOptions & BitmapCreateOptions.PreservePixelFormat) == 0
            ? CachedBitmap.GetClosestRenderingFormat(header.Format)
            : null;

    /// <summary>Copies the state of an image that decodes again for every request.</summary>
    /// <param name="source">The image that is cloned.</param>
    private void CopyNoCacheState(BitmapImage source)
    {
        _noCacheBytes = source._noCacheBytes;
        _noCacheFormat = source._noCacheFormat;
    }
}
