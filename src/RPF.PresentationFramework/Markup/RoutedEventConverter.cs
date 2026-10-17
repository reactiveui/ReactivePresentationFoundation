// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Xaml;

namespace System.Windows.Markup;

#nullable disable annotations

/// <summary>Converts qualified event names to registered routed events using XAML context services.</summary>
public sealed class RoutedEventConverter : TypeConverter
{
    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves canonical WPF parameter names and public metadata.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves canonical WPF parameter names and public metadata.")]
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves canonical WPF parameter names and public metadata.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves canonical WPF parameter names and public metadata.")]
    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType) => false;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves canonical WPF parameter names and public metadata.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves canonical WPF parameter names and public metadata.")]
    [SuppressMessage("Maintainability", "SST1442", Justification = "Preserves canonical WPF service resolution, type initialization, and failure ordering.")]
    [SuppressMessage("Maintainability", "SST1443", Justification = "Preserves canonical WPF service resolution, type initialization, and failure ordering.")]
    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object source)
    {
        if (source is string routedEventName && typeDescriptorContext is not null)
        {
            routedEventName = routedEventName.Trim();
            Type type = null;
            if (typeDescriptorContext.GetService(typeof(IXamlTypeResolver)) is IXamlTypeResolver resolver)
            {
                var separator = routedEventName.IndexOf('.');
                if (separator != -1)
                {
                    var typeName = routedEventName[..separator];
                    routedEventName = routedEventName[(separator + 1)..];
                    type = resolver.Resolve(typeName);
                }
            }

            if (type is null)
            {
                var schemaProvider = typeDescriptorContext.GetService(typeof(IXamlSchemaContextProvider)) as IXamlSchemaContextProvider;
                var ambientProvider = typeDescriptorContext.GetService(typeof(IAmbientProvider)) as IAmbientProvider;
                if (schemaProvider is not null && ambientProvider is not null)
                {
                    var styleType = schemaProvider.SchemaContext.GetXamlType(typeof(Style));
                    var ambientValue = ambientProvider.GetFirstAmbientValue([styleType], styleType.GetMember("TargetType"));
                    type = ambientValue?.Value as Type ?? typeof(FrameworkElement);
                }
            }

            if (type is not null)
            {
                for (var currentType = type; currentType is not null; currentType = currentType.BaseType)
                {
                    RuntimeHelpers.RunClassConstructor(currentType.TypeHandle);
                }

                var routedEvent = EventManager.GetRoutedEventFromName(routedEventName, type);
                if (routedEvent is not null)
                {
                    return routedEvent;
                }
            }
        }

        throw GetConvertFromException(source);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves canonical WPF parameter names and public metadata.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves canonical WPF parameter names and public metadata.")]
    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(destinationType);
        throw GetConvertToException(value, destinationType);
    }
}

#nullable restore annotations
