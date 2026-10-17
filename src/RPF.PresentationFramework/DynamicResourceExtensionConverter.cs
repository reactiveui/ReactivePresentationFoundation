// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace System.Windows;

/// <summary>Serializes a dynamic resource extension through its resource-key constructor.</summary>
#nullable disable annotations
public class DynamicResourceExtensionConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(InstanceDescriptor) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (destinationType == typeof(InstanceDescriptor))
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value is not DynamicResourceExtension extension)
            {
                throw new ArgumentException("The value must be a DynamicResourceExtension.", nameof(value));
            }

            return new InstanceDescriptor(typeof(DynamicResourceExtension).GetConstructor([typeof(object)]), new object[] { extension.ResourceKey });
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }
}
#nullable restore annotations
