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

    /// <summary>Whether the decoded image is a color image whose WIC pixels have no alpha, so that WPF converts it to <c>Bgr32</c>.</summary>
    private bool _opaqueColor;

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

        IImageDecoder decoder = ImageServices.Decoder;
        try
        {
            return FinishDecoded(decoder is IImageDecoderWithOptions withOptions ? withOptions.Decode(bytes, _createOptions) : decoder.Decode(bytes), bytes);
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
    }

    /// <summary>Converts the decoded image through its embedded color profile unless <see cref="BitmapCreateOptions.IgnoreColorProfile"/> is set.</summary>
    /// <param name="decoded">The decoded image.</param>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The image whose pixels are in the profile of the rendering format.</returns>
    private BitmapSource FinishDecoded(BitmapSource decoded, byte[] bytes)
    {
        _opaqueColor = OpaqueImageProbe.IsOpaqueColor(bytes);
        var converted = (_createOptions & BitmapCreateOptions.IgnoreColorProfile) != 0
            ? decoded
            : ColorProfileConversion.Convert(decoded, ColorProfileConversion.ReadFirstContext(bytes));
        return ToOpaqueRenderingFormat(converted);
    }

    /// <summary>Converts the pixels of an opaque color image to <c>Bgr32</c>, the closest rendering format of the <c>Bgr24</c> that WIC decodes, unless the pixel format is to be preserved.</summary>
    /// <param name="image">The decoded or transformed image.</param>
    /// <returns>The image in <c>Bgr32</c>, or <paramref name="image"/> when it is not an opaque color image, is not in <c>Bgra32</c> or must keep its format.</returns>
    private BitmapSource ToOpaqueRenderingFormat(BitmapSource image)
    {
        if (!_opaqueColor || (_createOptions & BitmapCreateOptions.PreservePixelFormat) != 0 || !((RPF.Presentation.IBgraBitmapPixels)image).HasBgra32Pixels || image.Format != PixelFormats.Bgra32)
        {
            return image;
        }

        var converted = new FormatConvertedBitmap(image, PixelFormats.Bgr32, null, 0);
        converted.Freeze();
        return converted;
    }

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
