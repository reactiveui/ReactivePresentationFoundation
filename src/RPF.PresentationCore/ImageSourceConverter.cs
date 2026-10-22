// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media.Imaging;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Converts image references and encoded image data into image resources.</summary>
public class ImageSourceConverter : TypeConverter
{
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

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value) => value switch
    {
        string text when text.Length != 0 => LoadUri(text, context),
        Uri uri => LoadUri(uri, context),
        byte[] bytes => BitmapSource.Decode(bytes),
        Stream stream => LoadStream(stream),
        _ => base.ConvertFrom(context, culture, value),
    };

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

    /// <summary>Loads an image URI using an available markup base URI.</summary>
    /// <param name="value">The string or URI reference.</param>
    /// <param name="context">The markup services.</param>
    /// <returns>The eagerly initialized image.</returns>
    internal static BitmapImage LoadUri(object value, IServiceProvider context)
    {
        var uri = value as Uri ?? new Uri((string)value, UriKind.RelativeOrAbsolute);
        var uriContext = GetUriContext(context);
        if (!uri.IsAbsoluteUri && uriContext?.BaseUri is { } baseUri)
        {
            uri = new(baseUri, uri);
        }

        return new(uri);
    }

    /// <summary>Finds the URI services supplied by a markup context.</summary>
    /// <param name="context">The optional service provider.</param>
    /// <returns>The URI context, when available.</returns>
    private static IUriContext GetUriContext(IServiceProvider context)
    {
        if (context is null)
        {
            return null;
        }

        return context is IUriContext direct ? direct : context.GetService(typeof(IUriContext)) as IUriContext;
    }

    /// <summary>Snapshots caller-owned stream data without closing the stream.</summary>
    /// <param name="stream">The encoded data at the current position.</param>
    /// <returns>The decoded bitmap snapshot.</returns>
    private static BitmapSource LoadStream(Stream stream)
    {
        using MemoryStream buffer = new();
        stream.CopyTo(buffer);
        return BitmapSource.Decode(buffer.GetBuffer().AsSpan(0, checked((int)buffer.Length)));
    }
}
