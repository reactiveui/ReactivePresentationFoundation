// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/FontTypeConverter.cs.
using System.ComponentModel;
using System.Globalization;
using System.Windows.Media;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>Converts a <see cref="GlyphRun"/> to the URI of the font part its font is written to in the package that is being serialized.</summary>
public class FontTypeConverter : ExpandableObjectConverter
{
    /// <summary>Determines whether a value of a type can be converted to a glyph run.</summary>
    /// <param name="context">The context; it is not used.</param>
    /// <param name="sourceType">The type to convert from.</param>
    /// <returns>True for <see cref="Uri"/>, as in WPF, although <see cref="ConvertFrom"/> refuses every value.</returns>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(Uri);

    /// <summary>Determines whether a glyph run can be converted to a type.</summary>
    /// <param name="context">The context; it is not used.</param>
    /// <param name="destinationType">The type to convert to.</param>
    /// <returns>True for <see cref="Uri"/>.</returns>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(Uri);

    /// <summary>Refuses every value: a part URI does not hold enough to restore a glyph run.</summary>
    /// <param name="context">The context.</param>
    /// <param name="culture">The culture.</param>
    /// <param name="value">The value to convert.</param>
    /// <returns>Nothing; the method always throws.</returns>
    /// <exception cref="NotSupportedException">Always, for a value that is not null.</exception>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        throw new NotSupportedException(XpsSerializationMessages.ConvertFromNotSupported);
    }

    /// <summary>Records that a glyph run uses its font on the current page and returns the URI of the font part.</summary>
    /// <param name="context">A provider of the <see cref="XpsSerializationManager"/> that is serializing.</param>
    /// <param name="culture">The culture; it is not used.</param>
    /// <param name="value">The glyph run.</param>
    /// <param name="destinationType">The type to convert to, which must be <see cref="Uri"/>.</param>
    /// <returns>The part name of the font, or null for a font whose embedding rights do not allow a font part.</returns>
    /// <exception cref="NotSupportedException">The destination type is not a URI.</exception>
    /// <exception cref="ArgumentException">The value is not a glyph run.</exception>
    /// <exception cref="XpsSerializationException">The context provides no serialization manager.</exception>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (destinationType != typeof(Uri))
        {
            throw new NotSupportedException(XpsSerializationMessages.ConvertToNotSupported);
        }

        return value is GlyphRun glyphRun
            ? XpsSerializationManager.From(context).Fonts.ComputeFontSubset(glyphRun)
            : throw new ArgumentException(XpsSerializationMessages.MustBeOfType(nameof(value), nameof(GlyphRun)), nameof(value));
    }
}
