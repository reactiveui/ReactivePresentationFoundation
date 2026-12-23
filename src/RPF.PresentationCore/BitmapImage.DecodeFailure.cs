// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Imaging/BitmapImage.cs and BitmapSource.cs.
namespace System.Windows.Media.Imaging;

/// <summary>Reports image data that cannot be decoded through <see cref="BitmapSource.DecodeFailed"/>.</summary>
public sealed partial class BitmapImage
{
    /// <summary>The dots per inch of the empty image that replaces data that cannot be decoded.</summary>
    private const int PlaceholderDpi = 96;

    /// <summary>The bytes per row of the empty image that replaces data that cannot be decoded.</summary>
    private const int PlaceholderStride = 4;

    /// <summary>Stores the failure of the last decode that was recovered from, until it is reported.</summary>
    private Exception? _decodeFailure;

    /// <summary>The header of the encoded image that was decoded last, which tells the pixel format a Windows imaging codec reports for it, or null when the container is not read.</summary>
    private ImageHeader? _probe;

    /// <summary>Whether the color profile of the encoded image was applied to the decoded pixels.</summary>
    private bool _profileApplied;

    /// <summary>Decodes encoded data. Data that a known container format holds but that cannot be decoded gives an empty image, and the failure is reported when the image is ready.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The decoded image, or a one pixel image when the data cannot be decoded.</returns>
    /// <remarks>
    /// As in WPF, the failure is reported through <see cref="BitmapSource.DecodeFailed"/> unless the cache option is <see cref="BitmapCacheOption.None"/>,
    /// which defers the decoding to the first use of the pixels. Data of no known container format is not decoded at all, and EndInit throws.
    /// </remarks>
    private BitmapSource DecodeBytes(byte[] bytes)
    {
        if (bytes.Length == 0)
        {
            throw ImagingFailures.NoComponent();
        }

        _probe = null;
        _profileApplied = false;
        IImageDecoder decoder = ImageServices.Decoder;
        try
        {
            var decoded = BuiltInImageDecoding.Decode(decoder, bytes, _createOptions);
            if (decoded is not null)
            {
                return FinishDecoded(decoded, bytes);
            }
        }
        catch (Exception failure) when (IsRecoverableDecodeFailure(bytes, failure))
        {
            _decodeFailure = failure;
            return Create(1, 1, PlaceholderDpi, PlaceholderDpi, PixelFormats.Pbgra32, null, new byte[PlaceholderStride], PlaceholderStride);
        }
        catch (Exception failure) when (ImagingFailures.IsMappable(failure))
        {
            var mapped = ImagingFailures.FromDecodeFailure(failure, BitmapContainers.Detect(bytes));
            if (ReferenceEquals(mapped, failure))
            {
                throw;
            }

            throw mapped;
        }

        throw new ArgumentException("The JPEG XR pixel format is not supported by BitmapImage.");
    }

    /// <summary>Converts the decoded image to the target pixel format, then through its color profile unless <see cref="BitmapCreateOptions.IgnoreColorProfile"/> is set.</summary>
    /// <param name="decoded">The decoded image.</param>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The image whose pixels are in the profile and format of the rendering format.</returns>
    private BitmapSource FinishDecoded(BitmapSource decoded, byte[] bytes)
    {
        _probe = ImageHeaderProbe.TryReadComplete(bytes);
        var context = (_createOptions & BitmapCreateOptions.IgnoreColorProfile) != 0 ? null : ColorProfileConversion.ReadFirstContext(bytes);
        _profileApplied = context is not null;
        if (JpegXrContainer.IsJpegXr(bytes) && (_profileApplied || !KeepsNativePixelFormat()))
        {
            decoded = KeepEncodedBytes(JpegXrDisplayConversion.Convert(decoded), decoded);
        }

        return ColorProfileConversion.Convert(ToTargetFormat(decoded), context);
    }

    /// <summary>Converts a decoded or transformed image to the pixel format that WPF gives a <see cref="BitmapImage"/>.</summary>
    /// <param name="image">The decoded or transformed image.</param>
    /// <returns>
    /// The image in the closest rendering format of its native format; in its native format when the cache option is <see cref="BitmapCacheOption.None"/>,
    /// as no cached bitmap follows the frame then, or when the pixel format is to be preserved.
    /// </returns>
    /// <remarks>
    /// An image host hands over BGRA pixels for most containers. The header of the encoded image gives the format that a Windows imaging codec reports
    /// for it (gray, indexed, 16-bit, CMYK), and <c>BitmapSource.GetClosestDUCEFormat</c> maps that format to the rendering format.
    /// The embedded color profile always converts to the closest rendering format, as <c>BitmapImage.FinalizeCreation</c> does.
    /// </remarks>
    private BitmapSource ToTargetFormat(BitmapSource image)
    {
        if (!((RPF.Presentation.IBgraBitmapPixels)image).HasBgra32Pixels)
        {
            return image;
        }

        PixelFormat current = image.Format;
        PixelFormat native = _probe is { } probe && NativeFormatConversion.IsHostFormat(current) ? probe.Format : current;
        bool keepNative = KeepsNativePixelFormat();
        bool closest = _profileApplied || !keepNative;
        PixelFormat unchanged = keepNative ? native : current;
        PixelFormat target = closest ? CachedBitmap.GetClosestRenderingFormat(native) : unchanged;

        var palette = _probe is { } header && header.Format == target ? header.Palette : null;
        return KeepEncodedBytes(NativeFormatConversion.ToFormat(image, target, palette), image);
    }

    /// <summary>Tells whether the pixels stay in the native format of the encoded image.</summary>
    /// <returns>True for the cache option <see cref="BitmapCacheOption.None"/> and for <see cref="BitmapCreateOptions.PreservePixelFormat"/>.</returns>
    private bool KeepsNativePixelFormat() =>
        _cacheOption == BitmapCacheOption.None || (_createOptions & BitmapCreateOptions.PreservePixelFormat) != 0;

    /// <summary>Reports the failure of the last decode that was recovered from.</summary>
    private void PublishDecodeFailure()
    {
        var failure = _decodeFailure;
        _decodeFailure = null;
        if (failure is null)
        {
            return;
        }

        RaiseDecodeFailed(new(failure));
    }

    /// <summary>Tells whether a failure to decode is one the image recovers from.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <param name="failure">The failure.</param>
    /// <returns>True for data of a known container format that is damaged.</returns>
    private bool IsRecoverableDecodeFailure(byte[] bytes, Exception failure) =>
        _cacheOption != BitmapCacheOption.None
        && BitmapContainers.Detect(bytes) != BitmapContainerFormat.Unknown
        && failure is FileFormatException or InvalidDataException or NotSupportedException or InvalidOperationException or ArgumentException or FormatException or IOException;
}
