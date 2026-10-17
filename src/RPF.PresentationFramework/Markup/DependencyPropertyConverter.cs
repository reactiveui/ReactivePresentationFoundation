// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Markup;

#nullable disable annotations

/// <summary>Converts qualified XAML property names to registered dependency property identities.</summary>
/// <remarks>Ambient template and BAML property resolution are not implemented.</remarks>
public sealed class DependencyPropertyConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(string) || sourceType == typeof(byte[]);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => false;

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF parameter name source.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Preserves the canonical WPF parameter name source.")]
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(source);
        if (source is DependencyProperty dependencyProperty)
        {
            return dependencyProperty;
        }

        if (source is string value)
        {
            value = value.Trim();
            var separator = value.LastIndexOf('.');
            if (separator >= 0)
            {
                var resolver = context.GetService(typeof(IXamlTypeResolver)) as IXamlTypeResolver;
                var owner = resolver!.Resolve(value[..separator]);
                if (owner is not null)
                {
                    var property = DependencyProperty.FromName(value[(separator + 1)..], owner);
                    if (property is not null)
                    {
                        return property;
                    }

                    throw GetConvertFromException(source);
                }
            }
        }

        throw new NotSupportedException("Cannot convert the value in attribute 'Property' to object of type 'System.Windows.DependencyProperty'.");
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType) =>
        throw GetConvertToException(value, destinationType);
}

#nullable restore annotations
