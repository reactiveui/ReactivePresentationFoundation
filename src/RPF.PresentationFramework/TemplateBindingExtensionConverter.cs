// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace System.Windows;

#nullable disable annotations
/// <summary>Describes how to construct a template binding extension from an instance.</summary>
public class TemplateBindingExtensionConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(InstanceDescriptor) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (destinationType != typeof(InstanceDescriptor))
        {
            return base.ConvertTo(context, culture, value, destinationType);
        }

        ArgumentNullException.ThrowIfNull(value);
        return value is TemplateBindingExtension extension
            ? new InstanceDescriptor(
                typeof(TemplateBindingExtension).GetConstructor([typeof(DependencyProperty)]),
                new object[] { extension.Property })
            : throw new ArgumentException(TemplateBindingResources.Format("MustBeOfType", "value", nameof(TemplateBindingExtension)), nameof(value));
    }
}
#nullable restore annotations
