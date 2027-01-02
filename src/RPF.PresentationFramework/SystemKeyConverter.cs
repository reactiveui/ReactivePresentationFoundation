// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace System.Windows;

/// <summary>Writes a system resource key as the static property that holds it, such as <c>{x:Static SystemColors.HighlightBrushKey}</c>.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "TypeDescriptor creates this converter through the TypeConverterAttribute of the system keys.")]
internal sealed class SystemKeyConverter : TypeConverter
{
    /// <summary>The ending of every property that holds a resource key.</summary>
    private const string KeySuffix = "Key";

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
        destinationType == typeof(MarkupExtension) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        if (destinationType != typeof(MarkupExtension) || value is not IStaticMemberKey key)
        {
            return base.ConvertTo(context, culture, value, destinationType);
        }

        var name = value.ToString() ?? string.Empty;
        var member = name.EndsWith(KeySuffix, StringComparison.Ordinal) ? name : name + KeySuffix;
        return new StaticExtension($"{OwnerName(context, key.OwnerType)}.{member}");
    }

    /// <summary>Gets the name of a type with the namespace prefix that the XAML under construction uses.</summary>
    /// <param name="context">The services of the XAML writer, if any.</param>
    /// <param name="owner">The type to name.</param>
    /// <returns>The prefixed name, or the plain name where no prefix is known.</returns>
    private static string OwnerName(ITypeDescriptorContext? context, Type owner)
    {
        var schema = (context?.GetService(typeof(IXamlSchemaContextProvider)) as IXamlSchemaContextProvider)?.SchemaContext;
        return schema is not null && context?.GetService(typeof(INamespacePrefixLookup)) is INamespacePrefixLookup prefixes
            ? new XamlTypeName(schema.GetXamlType(owner)).ToString(prefixes)
            : owner.Name;
    }
}
