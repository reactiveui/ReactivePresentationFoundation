// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf at tag v10.0.13.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Xaml;

namespace System.Windows.Markup;

#nullable disable annotations

/// <summary>Converts a XAML event setter handler name to a delegate.</summary>
/// <remarks>
/// Handler lookup uses the root object's method metadata, which must be preserved when trimming.
/// The routed event converter is also referenced by name and requires preservation when trimming.
/// </remarks>
public sealed class EventSetterHandlerConverter : TypeConverter
{
    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves WPF public parameter names for named arguments.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves WPF public parameter names for named arguments.")]
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves WPF public parameter names for named arguments.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves WPF public parameter names for named arguments.")]
    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType) => false;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves WPF public parameter names for named arguments.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves WPF public parameter names for named arguments.")]
    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object source)
    {
        ArgumentNullException.ThrowIfNull(typeDescriptorContext);
        ArgumentNullException.ThrowIfNull(source);
        if (!XamlObjectWriter.IsWriterServiceContext(typeDescriptorContext))
        {
            throw new ArgumentException("The parameter value is invalid.", nameof(typeDescriptorContext));
        }

        if (typeDescriptorContext.GetService(typeof(IRootObjectProvider)) is IRootObjectProvider root &&
            source is string handlerName &&
            typeDescriptorContext.GetService(typeof(IProvideValueTarget)) is IProvideValueTarget { TargetObject: EventSetter setter })
        {
            return RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled
                ? Delegate.CreateDelegate(setter.Event.HandlerType, root.RootObject, handlerName.Trim())
                : throw new NotSupportedException("Event handlers are bound by name only while RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled is true.");
        }

        throw GetConvertFromException(source);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves WPF public parameter names for named arguments.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves WPF public parameter names for named arguments.")]
    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object value, Type destinationType) =>
        throw GetConvertToException(value, destinationType);
}

#nullable restore annotations
