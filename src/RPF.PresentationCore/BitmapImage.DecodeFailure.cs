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

    /// <summary>Decodes encoded data. Data that a known container format holds but that cannot be decoded gives an empty image, and the failure is reported when the image is ready.</summary>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The decoded image, or a one pixel image when the data cannot be decoded.</returns>
    /// <remarks>
    /// As in WPF, the failure is reported through <see cref="BitmapSource.DecodeFailed"/> unless the cache option is <see cref="BitmapCacheOption.None"/>,
    /// which defers the decoding to the first use of the pixels. Data of no known container format is not decoded at all, and EndInit throws.
    /// </remarks>
    private BitmapSource DecodeBytes(byte[] bytes)
    {
        IImageDecoder decoder = ImageServices.Decoder;
        try
        {
            return decoder is IImageDecoderWithOptions withOptions ? withOptions.Decode(bytes, _createOptions) : decoder.Decode(bytes);
        }
        catch (Exception failure) when (IsRecoverableDecodeFailure(bytes, failure))
        {
            _decodeFailure = failure;
            return Create(1, 1, PlaceholderDpi, PlaceholderDpi, PixelFormats.Pbgra32, null, new byte[PlaceholderStride], PlaceholderStride);
        }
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
