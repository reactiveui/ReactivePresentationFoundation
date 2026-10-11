// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable
using System.ComponentModel;
using System.Globalization;
using System.Windows.Markup;
using System.Xaml.Schema;

namespace System.Xaml.Replacements;

/// <summary>Converts CLR types through XAML naming services.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "XamlValueConverter instantiates this canonical internal converter through reflection.")]
internal sealed class TypeTypeConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(string);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        return context is not null && value is string name && context.GetService(typeof(IXamlTypeResolver))is IXamlTypeResolver resolver
            ? resolver.Resolve(name)
            : base.ConvertFrom(context, culture, value);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (context is not null && value is Type type && destinationType == typeof(string) &&
             context.GetService(typeof(IXamlSchemaContextProvider))is IXamlSchemaContextProvider provider && provider.SchemaContext is not null)
        {
            var xamlType = provider.SchemaContext.GetXamlType(type);
            if (xamlType is not null && context.GetService(typeof(INamespacePrefixLookup))is INamespacePrefixLookup prefixes)
            {
                return new XamlTypeName(xamlType).ToString(prefixes);
            }
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }
}
