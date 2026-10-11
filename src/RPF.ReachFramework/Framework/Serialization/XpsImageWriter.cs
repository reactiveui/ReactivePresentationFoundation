// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/ImageSourceTypeConverter.cs.
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Xps.Packaging;
using MS.Internal;

namespace System.Windows.Xps.Serialization;

/// <summary>
/// Writes the bitmaps a document uses as image parts. A bitmap is written once for a document and related to each page that uses it:
/// a frame of a decoder keeps the encoded data of its JPEG, PNG, TIFF or HD Photo file and is shared by the file it came from, any other
/// bitmap is encoded as PNG and shared by the hash of its pixels.
/// </summary>
/// <param name="policy">The packaging policy the parts are written through.</param>
internal sealed class XpsImageWriter(BasePackagingPolicy policy)
{
    /// <summary>The separator of the media types a codec lists.</summary>
    private const char MimeTypeSeparator = ',';

    /// <summary>The number of bits in a byte, which a pixel row is rounded up to.</summary>
    private const int BitsPerByte = 8;

    /// <summary>The part names of the bitmaps written for the current document.</summary>
    private readonly Dictionary<BitmapSource, Uri> _documentImages = [with(ReferenceEqualityComparer.Instance)];

    /// <summary>The part names of the images written for the current document, by the location of the file a frame was decoded from.</summary>
    private readonly Dictionary<string, Uri> _sourceImages = [with(StringComparer.Ordinal)];

    /// <summary>The part names of the images written for the current document, by the hash of the pixels.</summary>
    private readonly Dictionary<string, Uri> _contentImages = [with(StringComparer.Ordinal)];

    /// <summary>The image parts the current page is related to.</summary>
    private readonly HashSet<Uri> _pageImages = [];

    /// <summary>Forgets the bitmaps of the previous document.</summary>
    internal void BeginDocument()
    {
        _documentImages.Clear();
        _sourceImages.Clear();
        _contentImages.Clear();
    }

    /// <summary>Forgets the image parts of the previous page.</summary>
    internal void BeginPage() => _pageImages.Clear();

    /// <summary>Gets the part name of a bitmap, writing the bitmap as an image part when the document does not hold it yet.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The part name of the image.</returns>
    internal Uri GetUri(BitmapSource bitmap)
    {
        ref var uri = ref CollectionsMarshal.GetValueRefOrAddDefault(_documentImages, bitmap, out _);
        uri ??= Resolve(bitmap);

        if (_pageImages.Add(uri))
        {
            policy.RelateResourceToCurrentPage(uri, XpsNames.ResourceRelationship);
        }

        return uri;
    }

    /// <summary>Gets the location of the file a frame was decoded from.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The absolute location, or null for a bitmap that does not come from a file.</returns>
    private static Uri? SourceOf(BitmapSource bitmap) =>
        bitmap is BitmapFrame { Decoder: { } decoder } && Uri.TryCreate(decoder.ToString(), UriKind.Absolute, out var source) ? source : null;

    /// <summary>Gets the media type of the file a frame was decoded from when XPS holds images of that type.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The media type, or null when the bitmap is not a frame of a decoder or the decoder reads a type XPS does not hold.</returns>
    private static string? SupportedTypeOf(BitmapSource bitmap)
    {
        if (bitmap is not BitmapFrame { Decoder.CodecInfo.MimeTypes: { } types })
        {
            return null;
        }

        foreach (var type in types.Split(MimeTypeSeparator, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            if (XpsNames.IsSupportedImage(type))
            {
                return type;
            }
        }

        return null;
    }

    /// <summary>Reads the data of the file a frame was decoded from.</summary>
    /// <param name="source">The location of the file.</param>
    /// <returns>The data, or null when the file cannot be read.</returns>
    private static byte[]? ReadSource(Uri source)
    {
        try
        {
            return BitmapImage.ReadUriBytes(source, XpsLoadingContext.ActivePackageUri);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or UriFormatException or InvalidOperationException or ArgumentException)
        {
            // The file cannot be read again, so the pixels are encoded instead.
            return null;
        }
    }

    /// <summary>Chooses the encoder of a bitmap that is encoded again: the one of the container the frame came from when XPS holds it, otherwise PNG.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The encoder.</returns>
    private static BitmapEncoder ChooseEncoder(BitmapSource bitmap)
    {
        if (bitmap is BitmapFrame { Decoder.CodecInfo: { } info })
        {
            var encoder = BitmapEncoder.Create(info.ContainerFormat);

            // The HD Photo encoder cannot save, and a GIF would lose the transparency.
            if (encoder is JpegBitmapEncoder or PngBitmapEncoder or TiffBitmapEncoder)
            {
                return encoder;
            }
        }

        return new PngBitmapEncoder();
    }

    /// <summary>Gets the media type an encoder writes.</summary>
    /// <param name="encoder">The encoder.</param>
    /// <returns>The first media type its codec lists.</returns>
    private static string MimeTypeOf(BitmapEncoder encoder)
    {
        var types = encoder.CodecInfo.MimeTypes;
        var separator = types.IndexOf(MimeTypeSeparator, StringComparison.Ordinal);
        return separator < 0 ? types : types[..separator];
    }

    /// <summary>Encodes a bitmap into a stream. A bitmap with a palette is converted to 32 bits first, which keeps its colors and transparency.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <param name="encoder">The encoder.</param>
    /// <param name="stream">The stream.</param>
    private static void Encode(BitmapSource bitmap, BitmapEncoder encoder, Stream stream)
    {
        if (bitmap.Palette is { Colors.Count: > 0 })
        {
            bitmap = new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);
        }

        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        encoder.Save(stream);
    }

    /// <summary>Computes the hash of the pixels of a bitmap, which tells two bitmaps with the same content apart from all others.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The hash with the format and the size of the bitmap.</returns>
    private static string ContentKey(BitmapSource bitmap)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var width = bitmap.PixelWidth;
        var height = bitmap.PixelHeight;
        var stride = ((width * bitmap.Format.BitsPerPixel) + BitsPerByte - 1) / BitsPerByte;
        hash.AppendData(System.Text.Encoding.UTF8.GetBytes(string.Create(Globalization.CultureInfo.InvariantCulture, $"{width}x{height}x{stride}:{bitmap.Format}")));
        if (bitmap.Palette is { Colors: { } colors })
        {
            foreach (var color in colors)
            {
                hash.AppendData([color.A, color.R, color.G, color.B]);
            }
        }

        var row = new byte[stride];
        for (var y = 0; y < height; y++)
        {
            bitmap.CopyPixels(new(0, y, width, 1), row, stride, 0);
            hash.AppendData(row);
        }

        return Convert.ToHexString(hash.GetHashAndReset());
    }

    /// <summary>Finds the part of a bitmap the document holds, or writes it.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns>The part name of the image.</returns>
    private Uri Resolve(BitmapSource bitmap)
    {
        var source = SourceOf(bitmap);
        var key = source?.OriginalString;
        var table = key is null ? _contentImages : _sourceImages;
        key ??= ContentKey(bitmap);
        ref var uri = ref CollectionsMarshal.GetValueRefOrAddDefault(table, key, out var exists);
        if (!exists)
        {
            uri = Write(bitmap, source);
        }

        return uri!;
    }

    /// <summary>Writes a bitmap as an image part of the current page: the data of the file it came from, or its pixels in a new encoding.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <param name="source">The location of the file the bitmap was decoded from, or null.</param>
    /// <returns>The part name of the image.</returns>
    private Uri Write(BitmapSource bitmap, Uri? source)
    {
        if (source is not null && SupportedTypeOf(bitmap) is { } type && ReadSource(source) is { } data)
        {
            var kept = policy.AcquireResourceStreamForXpsImage(type);
            var keptUri = kept.Uri;
            kept.Stream.Write(data);
            policy.ReleaseResourceStreamForXpsImage();
            return keptUri;
        }

        var encoder = ChooseEncoder(bitmap);
        var resource = policy.AcquireResourceStreamForXpsImage(MimeTypeOf(encoder));
        var uri = resource.Uri;
        Encode(bitmap, encoder, resource.Stream);
        policy.ReleaseResourceStreamForXpsImage();
        return uri;
    }
}
