// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Xaml.Schema;

/// <summary>Converts between XAML type descriptors and qualified type names.</summary>
#nullable disable annotations
public class XamlTypeTypeConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(string);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (context is not null && value is string text && context.GetService(typeof(IXamlNamespaceResolver)) is IXamlNamespaceResolver resolver)
        {
            var name = XamlTypeName.Parse(text, resolver);
            if (context.GetService(typeof(IXamlSchemaContextProvider)) is IXamlSchemaContextProvider provider && provider.SchemaContext is XamlSchemaContext schema)
            {
                return Resolve(schema, name);
            }
        }

        return base.ConvertFrom(context, culture, value);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        return context is not null && value is XamlType type && destinationType == typeof(string) && context.GetService(typeof(INamespacePrefixLookup)) is INamespacePrefixLookup lookup
            ? new XamlTypeName(type).ToString(lookup)
            : base.ConvertTo(context, culture, value, destinationType);
    }

    /// <summary>Resolves known names and recursively constructs descriptors for unknown names.</summary>
    /// <param name="schema">The schema context used for resolution and unknown descriptors.</param>
    /// <param name="name">The qualified type name.</param>
    /// <returns>The resolved or unknown descriptor.</returns>
    private static XamlType Resolve(XamlSchemaContext schema, XamlTypeName name)
    {
        var known = schema.GetXamlType(name);
        if (known is not null)
        {
            return known;
        }

        XamlType[] arguments = null;
        if (name.TypeArguments.Count > 0)
        {
            arguments = new XamlType[name.TypeArguments.Count];
            for (var i = 0; i < arguments.Length; ++i)
            {
                arguments[i] = Resolve(schema, name.TypeArguments[i]);
            }
        }

        return new(name.Namespace, name.Name, arguments, schema);
    }
}
#nullable restore annotations
