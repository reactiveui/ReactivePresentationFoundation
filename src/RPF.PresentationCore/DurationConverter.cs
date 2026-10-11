// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

#nullable disable

namespace System.Windows;

/// <summary>Converts durations to and from text or constructor descriptors.</summary>
public class DurationConverter : TypeConverter
{
    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Canonical WPF metadata names these arguments td and t.")]
    [SuppressMessage("StyleSharp", "SST1318", Justification = "Canonical WPF metadata names these arguments td and t.")]
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t) => t == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Canonical WPF metadata names these arguments td and cultureInfo.")]
    [SuppressMessage("StyleSharp", "SST1318", Justification = "Canonical WPF metadata names these arguments td and cultureInfo.")]
    public override object ConvertFrom(ITypeDescriptorContext td, CultureInfo cultureInfo, object value)
    {
        if (value is not string text)
        {
            return base.ConvertFrom(td, cultureInfo, value);
        }

        text = text.Trim();
        return text switch
        {
            "Automatic" => Duration.Automatic,
            "Forever" => Duration.Forever,
            _ => ParseTimeSpan(text, cultureInfo),
        };
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Canonical WPF metadata names this argument cultureInfo.")]
    [SuppressMessage("StyleSharp", "SST1318", Justification = "Canonical WPF metadata names this argument cultureInfo.")]
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo cultureInfo, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is not Duration duration || (destinationType != typeof(string) && destinationType != typeof(InstanceDescriptor)))
        {
            return base.ConvertTo(context, cultureInfo, value, destinationType);
        }

        if (destinationType == typeof(string))
        {
            return duration.HasTimeSpan ? duration.TimeSpan.ToString() : duration.ToString();
        }

        return duration.HasTimeSpan
            ? new InstanceDescriptor(typeof(Duration).GetConstructor([typeof(TimeSpan)]), new object[] { duration.TimeSpan })
            : new InstanceDescriptor(typeof(Duration).GetProperty(duration == Duration.Automatic ? nameof(Duration.Automatic) : nameof(Duration.Forever)), null);
    }

    /// <summary>Parses finite text while retaining the TimeSpan conversion error.</summary>
    /// <param name="text">The trimmed duration text.</param>
    /// <param name="cultureInfo">The input culture.</param>
    /// <returns>A finite duration.</returns>
    private static Duration ParseTimeSpan(string text, CultureInfo cultureInfo)
    {
        try
        {
            return new(TimeSpan.Parse(text, cultureInfo));
        }
        catch (FormatException error)
        {
            throw new FormatException($"{text} is not a valid value for {nameof(TimeSpan)}.", error);
        }
    }
}
