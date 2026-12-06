// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable
using System.ComponentModel;
using System.Globalization;

namespace System.Xaml;

/// <summary>Converts event handler names using the XAML root and destination services.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "XamlValueConverter instantiates this canonical internal converter through reflection.")]
internal sealed class EventConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is string name && context?.GetService(typeof(IRootObjectProvider))is IRootObjectProvider root)
        {
            var target = root.RootObject;
            if (context.GetService(typeof(IDestinationTypeProvider))is IDestinationTypeProvider destination)
            {
                var delegateType = destination.GetDestinationType();
                if (target is not null && delegateType is not null)
                {
                    return RPF.XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled
                        ? Delegate.CreateDelegate(delegateType, target, name)
                        : throw new NotSupportedException("Event handlers are bound by name only while RPF.ReflectionFallbackEnabled is true.");
                }
            }
        }

        return base.ConvertFrom(context, culture, value);
    }
}
