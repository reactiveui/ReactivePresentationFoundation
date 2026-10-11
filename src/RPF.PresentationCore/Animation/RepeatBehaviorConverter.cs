// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Media.Animation;

#nullable disable

/// <summary>Converts repeat behaviors to and from text and instance descriptors.</summary>
public sealed class RepeatBehaviorConverter : TypeConverter
{
    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches canonical WPF parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches canonical WPF parameter names.")]
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t) => t == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches canonical WPF parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches canonical WPF parameter names.")]
    public override object ConvertFrom(ITypeDescriptorContext td, CultureInfo cultureInfo, object value)
    {
        var stringValue = value as string;
        if (stringValue is not null)
        {
            stringValue = stringValue.Trim();
            if (stringValue == "Forever")
            {
                return RepeatBehavior.Forever;
            }

            if (stringValue.Length > 0 && stringValue[^1] == 'x')
            {
                var count = (double)RPF.RuntimeTypeRegistry.GetConverter(typeof(double)).ConvertFrom(td, cultureInfo, stringValue.TrimEnd('x'));
                return new RepeatBehavior(count);
            }
        }

        var duration = (TimeSpan)RPF.RuntimeTypeRegistry.GetConverter(typeof(TimeSpan)).ConvertFrom(td, cultureInfo, stringValue);
        return new RepeatBehavior(duration);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Matches canonical WPF parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Matches canonical WPF parameter names.")]
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo cultureInfo, object value, Type destinationType)
    {
        if (value is RepeatBehavior repeatBehavior && destinationType is not null)
        {
            if (destinationType == typeof(InstanceDescriptor))
            {
                if (repeatBehavior == RepeatBehavior.Forever)
                {
                    return new InstanceDescriptor(typeof(RepeatBehavior).GetProperty(nameof(RepeatBehavior.Forever)), null);
                }

                if (repeatBehavior.HasCount)
                {
                    return new InstanceDescriptor(typeof(RepeatBehavior).GetConstructor([typeof(double)]), new object[] { repeatBehavior.Count });
                }

                if (repeatBehavior.HasDuration)
                {
                    return new InstanceDescriptor(typeof(RepeatBehavior).GetConstructor([typeof(TimeSpan)]), new object[] { repeatBehavior.Duration });
                }
            }
            else if (destinationType == typeof(string))
            {
                return repeatBehavior.InternalToString(null, cultureInfo);
            }
        }

        return base.ConvertTo(context, cultureInfo, value, destinationType);
    }
}
