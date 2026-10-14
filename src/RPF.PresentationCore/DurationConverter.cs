// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace System.Windows;

/// <summary>Converts durations to and from text or constructor descriptors.</summary>
public class DurationConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(InstanceDescriptor) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
    {
        if (value is not string text)
        {
            return base.ConvertFrom(context, culture, value);
        }

        text = text.Trim();
        return text switch
        {
            "Automatic" => Duration.Automatic,
            "Forever" => Duration.Forever,
            _ => new Duration(TimeSpan.Parse(text, culture ?? CultureInfo.CurrentCulture)),
        };
    }

    /// <inheritdoc/>
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is Duration duration)
        {
            if (destinationType == typeof(string))
            {
                return duration.HasTimeSpan ? duration.TimeSpan.ToString("c", culture ?? CultureInfo.CurrentCulture) : duration.ToString();
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                return duration.HasTimeSpan
                    ? new InstanceDescriptor(typeof(Duration).GetConstructor([typeof(TimeSpan)])!, new object[] { duration.TimeSpan })
                    : new InstanceDescriptor(typeof(Duration).GetProperty(duration == Duration.Automatic ? nameof(Duration.Automatic) : nameof(Duration.Forever))!, null);
            }
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }
}
