// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Converts brushes to and from their WPF text representation.</summary>
public sealed class BrushConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType != typeof(string)
            ? base.CanConvertTo(context, destinationType)
            : context?.Instance switch
            {
                null => true,
                Brush brush => brush.CanSerializeToString(),
                _ => throw new ArgumentException("The conversion context instance must be a Brush.", nameof(context)),
            };

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is null)
        {
            throw GetConvertFromException(value);
        }

        return value is string source
            ? ParseBrush(source, context)
            : base.ConvertFrom(context, culture, value);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (destinationType == typeof(string) && value is Brush brush)
        {
            if (context?.Instance is not null && !brush.CanSerializeToString())
            {
                throw new NotSupportedException("This brush cannot be represented completely as text.");
            }

            return brush.ConvertToString(null, culture);
        }

        return base.ConvertTo(context, culture, value, destinationType!);
    }

    /// <summary>Parses invariant brush text while preserving the shared named-brush cache.</summary>
    /// <param name="source">The nonnull brush text.</param>
    /// <param name="context">The converter context used for relative profile URIs.</param>
    /// <returns>A frozen named brush or an independent mutable numeric brush.</returns>
    private static SolidColorBrush ParseBrush(string source, ITypeDescriptorContext context)
    {
        var trimmed = source.Trim();
        if (trimmed.Length == 0)
        {
            throw new FormatException("Empty string not allowed.");
        }

        return GeneratedNamedColor.TryParse(trimmed, out var named)
            ? Brushes.GetFrozenNamed(named)
            : new(ColorParser.Parse(trimmed, CultureInfo.InvariantCulture, context));
    }
}
