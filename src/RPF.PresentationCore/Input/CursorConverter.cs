// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/CursorConverter.cs.
using System.ComponentModel;
using System.Globalization;
using System.IO.Packaging;
using System.Windows.Media;
using System.Windows.Navigation;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Converts cursors to and from their names, such as Arrow, and loads cursor files named by a path or URI.</summary>
public class CursorConverter : TypeConverter
{
    /// <summary>The file extension of a cursor file.</summary>
    private const string CursorExtension = ".cur";

    /// <summary>The file extension of an animated cursor file.</summary>
    private const string AnimatedCursorExtension = ".ani";

    /// <summary>The standard cursors, in the order of their <see cref="CursorType"/> values.</summary>
    private static readonly Cursor[] StandardCursors =
    [
        Cursors.None,
        Cursors.No,
        Cursors.Arrow,
        Cursors.AppStarting,
        Cursors.Cross,
        Cursors.Help,
        Cursors.IBeam,
        Cursors.SizeAll,
        Cursors.SizeNESW,
        Cursors.SizeNS,
        Cursors.SizeNWSE,
        Cursors.SizeWE,
        Cursors.UpArrow,
        Cursors.Wait,
        Cursors.Hand,
        Cursors.Pen,
        Cursors.ScrollNS,
        Cursors.ScrollWE,
        Cursors.ScrollAll,
        Cursors.ScrollN,
        Cursors.ScrollS,
        Cursors.ScrollW,
        Cursors.ScrollE,
        Cursors.ScrollNW,
        Cursors.ScrollNE,
        Cursors.ScrollSW,
        Cursors.ScrollSE,
        Cursors.ArrowCD,
    ];

    /// <summary>Reports that text is the only source type that converts to a cursor.</summary>
    /// <param name="context">The format context.</param>
    /// <param name="sourceType">The type to convert from.</param>
    /// <returns>Whether the source type is <see cref="string"/>.</returns>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

    /// <summary>Reports that text is the only destination type that a cursor converts to.</summary>
    /// <param name="context">The format context.</param>
    /// <param name="destinationType">The type to convert to.</param>
    /// <returns>Whether the destination type is <see cref="string"/>.</returns>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(string);

    /// <summary>Converts a standard cursor name, or the path or URI of a cursor or animated cursor file, to a cursor.</summary>
    /// <param name="context">The format context, which may supply the base URI of a relative path.</param>
    /// <param name="culture">The culture of the text.</param>
    /// <param name="value">The text to convert.</param>
    /// <returns>The cursor, or null for empty text.</returns>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is not string text)
        {
            throw GetConvertFromException(value);
        }

        text = text.Trim();
        if (text.Length == 0)
        {
            // Empty text means no cursor.
            return null;
        }

        if (text.LastIndexOf('.') == -1)
        {
            var cursorType = Enum.Parse<CursorType>(text);
            if (Enum.IsDefined(cursorType))
            {
                return StandardCursors[(int)cursorType];
            }
        }
        else if (text.EndsWith(CursorExtension, StringComparison.OrdinalIgnoreCase) || text.EndsWith(AnimatedCursorExtension, StringComparison.OrdinalIgnoreCase))
        {
            return LoadCursor(context, text);
        }

        throw GetConvertFromException(value);
    }

    /// <summary>Writes a cursor as its name or file path.</summary>
    /// <param name="context">The format context.</param>
    /// <param name="culture">The culture of the text.</param>
    /// <param name="value">The cursor; any other value gives the empty text.</param>
    /// <param name="destinationType">The type to convert to.</param>
    /// <returns>The text of the cursor.</returns>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (destinationType != typeof(string))
        {
            throw GetConvertToException(value, destinationType);
        }

        return value is Cursor cursor ? cursor.ToString() : string.Empty;
    }

    /// <inheritdoc/>
    public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context) => new(StandardCursors);

    /// <inheritdoc/>
    public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
    {
        _ = context;
        return true;
    }

    /// <summary>Loads a cursor file from a local path, or from a pack or web address, resolving a relative reference against the context base.</summary>
    /// <param name="context">The format context, which may supply the base URI.</param>
    /// <param name="text">The path or URI of the cursor file.</param>
    /// <returns>The cursor.</returns>
    private static Cursor LoadCursor(ITypeDescriptorContext context, string text)
    {
        var holder = TypeConverterHelper.GetUriFromUriContext(context, text);
        var finalUri = holder.OriginalUri;
        if (!finalUri.IsAbsoluteUri)
        {
            finalUri = new(holder.BaseUri ?? BaseUriHelper.BaseUri, finalUri);
        }

        if (finalUri.IsFile)
        {
            return new(finalUri.LocalPath);
        }

        using var response = WpfWebRequestHelper.CreateRequest(finalUri).GetResponse();
        using var stream = response.GetResponseStream();
        return new(stream);
    }
}

#nullable restore annotations
