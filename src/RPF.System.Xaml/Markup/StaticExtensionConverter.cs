// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;

namespace System.Windows.Markup;

/// <summary>Describes a static extension through its current member constructor argument.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "TypeDescriptor instantiates this internal converter through StaticExtension's TypeConverterAttribute.")]
internal sealed class StaticExtensionConverter : TypeConverter
{
    /// <summary>Caches only the public constructor of the owned extension type.</summary>
    private static readonly ConstructorInfo _memberConstructor = typeof(StaticExtension).GetConstructor([typeof(string)])!;

    /// <summary>Initializes a new instance of the <see cref="StaticExtensionConverter"/> class for public component-model discovery.</summary>
    [SuppressMessage("Style", "SST1433", Justification = "Public parameterless construction is discovered by TypeDescriptor although the converter type is internal.")]
    public StaticExtensionConverter()
    {
    }

    /// <summary>Reports the public constructor-descriptor capability while retaining base conversions.</summary>
    /// <param name="context">Optional component-model context.</param>
    /// <param name="destinationType">The requested output type.</param>
    /// <returns>Whether the requested destination is supported.</returns>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
        destinationType == typeof(InstanceDescriptor) || base.CanConvertTo(context, destinationType);

    /// <summary>Creates a constructor descriptor or delegates ordinary conversion to the base converter.</summary>
    /// <param name="context">Optional component-model context.</param>
    /// <param name="culture">Optional conversion culture.</param>
    /// <param name="value">The extension to describe.</param>
    /// <param name="destinationType">The requested output type.</param>
    /// <returns>The descriptor or the base converter's output.</returns>
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (destinationType != typeof(InstanceDescriptor))
        {
            return base.ConvertTo(context, culture, value, destinationType);
        }

        if (value is not StaticExtension extension)
        {
            throw new ArgumentException("The value must be a StaticExtension.");
        }

        return new InstanceDescriptor(_memberConstructor, new object?[] { extension.Member }, isComplete: true);
    }
}
