// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/ImageSourceConverter.cs.
using System.Buffers.Binary;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media.Imaging;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Converts image references and encoded image data into image resources.</summary>
public class ImageSourceConverter : TypeConverter
{
    /// <summary>The signature that starts an OLE object header.</summary>
    private const short ObjectHeaderSignature = 0x1c15;

    /// <summary>The shortest array that holds the signature and the header size.</summary>
    private const int ObjectHeaderMinimumLength = 4;

    /// <summary>The offset of the header size in an OLE object header.</summary>
    private const int HeaderSizeOffset = 2;

    /// <summary>The offset, from the end of the header, of the class name of the wrapped picture.</summary>
    private const int ClassNameOffset = 12;

    /// <summary>The number of bytes after the header in which the start of the bitmap is searched.</summary>
    private const int BitmapSearchLength = 510;

    /// <summary>The class name of a wrapped paintbrush picture.</summary>
    private const string PaintbrushName = "PBrush";

    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string)
        || sourceType == typeof(Uri) || sourceType == typeof(Stream) || sourceType == typeof(byte[]) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType)
    {
        if (destinationType != typeof(string))
        {
            return base.CanConvertTo(context, destinationType);
        }

        return context?.Instance is null || (context.Instance is ImageSource source
            ? source.CanSerializeImage()
            : throw new ArgumentException("The context instance must be an ImageSource.", nameof(context)));
    }

    /// <summary>Converts text, a URI, a stream or encoded bytes to the first frame of the image.</summary>
    /// <param name="context">The format context, which may supply the base URI of relative references.</param>
    /// <param name="culture">The culture of the text.</param>
    /// <param name="value">The text or URI naming an image, a stream of encoded image data, or encoded image bytes.</param>
    /// <returns>The first frame of the image.</returns>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is null)
        {
            throw GetConvertFromException(value);
        }

        if (value is Uri or string { Length: > 0 })
        {
            var holder = TypeConverterHelper.GetUriFromUriContext(context, value);
            return BitmapFrame.CreateFromUri(holder.BaseUri, holder.OriginalUri, BitmapCreateOptions.None, BitmapCacheOption.Default, null);
        }

        if (value is byte[] bytes)
        {
            // Data that Access pushes into a database is wrapped in an OLE object header, so unwrap it first.
            Stream data = GetBitmapStream(bytes) ?? new MemoryStream(bytes);
            return BitmapFrame.Create(data, BitmapCreateOptions.None, BitmapCacheOption.Default);
        }

        return value is Stream stream
            ? BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.Default)
            : base.ConvertFrom(context, culture, value);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (destinationType == typeof(string) && value is ImageSource source)
        {
            if (context?.Instance is not null && !source.CanSerializeImage())
            {
                throw new NotSupportedException("The image cannot be serialized as a URI string.");
            }

            return source.ToString(culture);
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }

    /// <summary>Unwraps an image that an OLE object header wraps, as in pictures that Access stores in a database.</summary>
    /// <param name="rawData">The bytes that may start with an OLE object header.</param>
    /// <returns>A stream positioned at the bitmap data, or null when the bytes are not a wrapped paintbrush picture.</returns>
    private static MemoryStream GetBitmapStream(byte[] rawData)
    {
        if (rawData.Length < ObjectHeaderMinimumLength || BinaryPrimitives.ReadInt16LittleEndian(rawData) != ObjectHeaderSignature)
        {
            return null;
        }

        // The header size says how much goo precedes the object data, and the class name follows at a fixed offset.
        int headerSize = BinaryPrimitives.ReadInt16LittleEndian(rawData.AsSpan(HeaderSizeOffset));
        if (System.Text.Encoding.ASCII.GetString(rawData, headerSize + ClassNameOffset, PaintbrushName.Length) != PaintbrushName)
        {
            return null;
        }

        // The bitmap starts with BM somewhere in the 510 bytes after the header.
        var end = Math.Min(headerSize + BitmapSearchLength, rawData.Length - 1);
        for (var index = headerSize + ClassNameOffset + PaintbrushName.Length; index < end; index++)
        {
            if (rawData[index] == (byte)'B' && rawData[index + 1] == (byte)'M')
            {
                return new(rawData, index, rawData.Length - index);
            }
        }

        return null;
    }
}
