// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Decodes the containers RPF has a managed codec for, and passes the other containers to the image decoder of the host.</summary>
/// <remarks>JPEG XR (HD Photo) files are decoded by the managed port of the reference codec on every platform, whatever host is registered.</remarks>
internal static class BuiltInImageDecoding
{
    /// <summary>The managed format table index of the extended 32-bit RGB GUID.</summary>
    private const int ExtendedRgbFormat = 0x80;

    /// <summary>Decodes the first frame of an encoded image.</summary>
    /// <param name="host">The image decoder of the host, used for the containers without a managed codec.</param>
    /// <param name="bytes">The encoded image.</param>
    /// <param name="options">The creation options passed to a host decoder that takes them.</param>
    /// <returns>The decoded image, or null when WPF rejects the JPEG XR display format.</returns>
    internal static BitmapSource? Decode(IImageDecoder host, byte[] bytes, BitmapCreateOptions options)
    {
        if (JpegXrContainer.IsJpegXr(bytes))
        {
            var decoder = new JpegXrDecoder(bytes);
            return decoder.NativeFormat.FormatIndex == ExtendedRgbFormat ? null : decoder.ToBitmapSource();
        }

        return host is IImageDecoderWithOptions withOptions ? withOptions.Decode(bytes, options) : host.Decode(bytes);
    }

    /// <summary>Decodes the first frame of an encoded image without creation options.</summary>
    /// <param name="host">The image decoder of the host, used for the containers without a managed codec.</param>
    /// <param name="bytes">The encoded image.</param>
    /// <returns>The decoded image.</returns>
    internal static BitmapSource Decode(IImageDecoder host, byte[] bytes) =>
        JpegXrContainer.IsJpegXr(bytes) ? JpegXrDecoder.Decode(bytes) : host.Decode(bytes);
}
