// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Converts cursors to and from their names, such as Arrow.</summary>
public class CursorConverter : TypeConverter
{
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

    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is null)
        {
            throw GetConvertFromException(value);
        }

        if (value is not string name)
        {
            return base.ConvertFrom(context, culture, value);
        }

        if (name.Length == 0)
        {
            return null;
        }

        if (!Enum.TryParse(name, false, out CursorType cursorType) || !Enum.IsDefined(cursorType) || cursorType.ToString() != name)
        {
            throw new ArgumentException($"'{name}' is not a valid cursor name.", nameof(value));
        }

        return StandardCursors[(int)cursorType];
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType) =>
        destinationType == typeof(string) && value is Cursor cursor
            ? cursor.ToString()
            : base.ConvertTo(context, culture, value, destinationType);

    /// <inheritdoc/>
    public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext context) => new(StandardCursors);

    /// <inheritdoc/>
    public override bool GetStandardValuesSupported(ITypeDescriptorContext context)
    {
        _ = context;
        return true;
    }
}

#nullable restore annotations
