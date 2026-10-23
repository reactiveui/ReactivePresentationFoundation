// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf at commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Xaml;
using System.Xaml.Schema;

namespace System.Windows.Markup;

#nullable disable annotations

/// <summary>Converts a setter value using the converter declared by its dependency property.</summary>
public sealed class SetterTriggerConditionValueConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(string) || sourceType == typeof(byte[]);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => false;

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF parameter name source.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Preserves the canonical WPF parameter name source.")]
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source) =>
        ResolveValue(context, null, culture, source);

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType) =>
        throw GetConvertToException(value, destinationType);

    /// <summary>Converts a textual value with the schema converter for the target dependency property.</summary>
    /// <param name="serviceProvider">The XAML conversion services.</param>
    /// <param name="property">The destination dependency property, when known.</param>
    /// <param name="culture">The culture associated with the XAML assignment.</param>
    /// <param name="source">The raw value supplied by the XAML reader.</param>
    /// <returns>The converted property value or the original value when no conversion applies.</returns>
    internal static object ResolveValue(ITypeDescriptorContext serviceProvider, DependencyProperty property, CultureInfo culture, object source)
    {
        ArgumentNullException.ThrowIfNull(serviceProvider);
        ArgumentNullException.ThrowIfNull(source);
        if (!NeedsConversion(source))
        {
            return source;
        }

        if (serviceProvider.GetService(typeof(IXamlSchemaContextProvider)) is not IXamlSchemaContextProvider schemaProvider)
        {
            throw new NotSupportedException("Cannot convert the value in attribute 'Value' to object of type 'System.Object'.");
        }

        if (property is null)
        {
            return source;
        }

        var ownerType = schemaProvider.SchemaContext.GetXamlType(property.OwnerType);
        var member = ownerType.GetMember(property.Name) ?? ownerType.GetAttachableMember(property.Name);
        var descriptor = GetConverter(schemaProvider.SchemaContext, member, property);
        if (descriptor?.ConverterType is null)
        {
            return source;
        }

        return member?.Type.UnderlyingType == typeof(bool)
            ? ConvertBoolean(serviceProvider, culture, source)
            : descriptor.ConverterInstance.ConvertFrom(serviceProvider, culture, source);
    }

    /// <summary>Converts Boolean text and the canonical one-byte Boolean representation.</summary>
    /// <param name="serviceProvider">The XAML conversion services.</param>
    /// <param name="culture">The assignment culture.</param>
    /// <param name="source">The raw Boolean representation.</param>
    /// <returns>The converted Boolean value.</returns>
    private static object ConvertBoolean(ITypeDescriptorContext serviceProvider, CultureInfo culture, object source)
    {
        if (source is string)
        {
            return new BooleanConverter().ConvertFrom(serviceProvider, culture, source);
        }

        if (source is byte[] { Length: 1 } bytes)
        {
            return bytes[0] != 0;
        }

        throw new NotSupportedException("Cannot convert the value in attribute 'Value' to object of type 'System.Object'.");
    }

    /// <summary>Finds a member converter before falling back to its declared value type.</summary>
    /// <param name="schemaContext">The active XAML schema context.</param>
    /// <param name="member">The matching CLR or attached member, when present.</param>
    /// <param name="property">The destination dependency property.</param>
    /// <returns>The selected converter descriptor.</returns>
    private static XamlValueConverter<TypeConverter> GetConverter(XamlSchemaContext schemaContext, XamlMember member, DependencyProperty property) =>
        member is null
            ? schemaContext.GetXamlType(property.PropertyType).TypeConverter
            : member.TypeConverter ?? member.Type.TypeConverter;

    /// <summary>Checks the source representations converted by the WPF value converter.</summary>
    /// <param name="source">The raw assignment value.</param>
    /// <returns>Whether schema-based conversion is needed.</returns>
    private static bool NeedsConversion(object source) => source is string or byte[] or Stream;
}

#nullable restore annotations
