// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses those portions under the MIT license.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows.Media.Animation;

namespace System.Windows;

#nullable disable

/// <summary>Converts key times to and from text and instance descriptors.</summary>
public class KeyTimeConverter : TypeConverter
{
    /// <summary>Converts between fractions and percentages.</summary>
    private const double PercentScale = 100.0;

    /// <inheritdoc/>
    [SuppressMessage(
        "Naming",
        "CA1725",
        Justification = "Preserves canonical WPF parameter names.")]
    [SuppressMessage(
        "Naming",
        "SST1318",
        Justification = "Preserves canonical WPF parameter names.")]
    public override bool CanConvertFrom(
        ITypeDescriptorContext typeDescriptorContext,
        Type type) => type == typeof(string) || base.CanConvertFrom(
            typeDescriptorContext,
            type);

    /// <inheritdoc/>
    [SuppressMessage(
        "Naming",
        "CA1725",
        Justification = "Preserves canonical WPF parameter names.")]
    [SuppressMessage(
        "Naming",
        "SST1318",
        Justification = "Preserves canonical WPF parameter names.")]
    public override bool CanConvertTo(
        ITypeDescriptorContext typeDescriptorContext,
        Type type) => type == typeof(InstanceDescriptor) || type == typeof(string) || base.CanConvertTo(
            typeDescriptorContext,
            type);

    /// <inheritdoc/>
    [SuppressMessage(
        "Naming",
        "CA1725",
        Justification = "Preserves canonical WPF parameter names.")]
    [SuppressMessage(
        "Naming",
        "SST1318",
        Justification = "Preserves canonical WPF parameter names.")]
    [SuppressMessage(
        "Style",
        "SST1473",
        Justification = "Preserves the exact source-guided 100-percent boundary before division.")]
    public override object ConvertFrom(
        ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value)
    {
        if (value is not string text)
        {
            return base.ConvertFrom(
                typeDescriptorContext,
                cultureInfo,
                value);
        }

        text = text.Trim();
        if (text == "Uniform")
        {
            return KeyTime.Uniform;
        }

        if (text == "Paced")
        {
            return KeyTime.Paced;
        }

        // Deliberately indexes empty text to preserve the source-guided exception.
        if (text[^1] == '%')
        {
            var percent = (double)RPF.RuntimeTypeRegistry.GetConverter(typeof(double)).ConvertFrom(
                typeDescriptorContext,
                cultureInfo,
                text.TrimEnd('%'));
            if (percent == 0.0)
            {
                return KeyTime.FromPercent(0.0);
            }

            return KeyTime.FromPercent(percent == PercentScale ? 1.0 : percent / PercentScale);
        }

        var timeSpan = (TimeSpan)RPF.RuntimeTypeRegistry.GetConverter(typeof(TimeSpan)).ConvertFrom(
            typeDescriptorContext,
            cultureInfo,
            text);
        return KeyTime.FromTimeSpan(timeSpan);
    }

    /// <inheritdoc/>
    [SuppressMessage(
        "Naming",
        "CA1725",
        Justification = "Preserves canonical WPF parameter names.")]
    [SuppressMessage(
        "Naming",
        "SST1318",
        Justification = "Preserves canonical WPF parameter names.")]
    public override object ConvertTo(
        ITypeDescriptorContext typeDescriptorContext,
        CultureInfo cultureInfo,
        object value,
        Type destinationType)
    {
        if (value is not KeyTime keyTime || (destinationType != typeof(InstanceDescriptor) && destinationType != typeof(string)))
        {
            return base.ConvertTo(
                typeDescriptorContext,
                cultureInfo,
                value,
                destinationType);
        }

        if (destinationType == typeof(InstanceDescriptor))
        {
            return CreateDescriptor(keyTime);
        }

        if (keyTime.Type == KeyTimeType.Uniform)
        {
            return "Uniform";
        }

        if (keyTime.Type == KeyTimeType.Paced)
        {
            return "Paced";
        }

        if (keyTime.Type == KeyTimeType.Percent)
        {
            var percent = (string)RPF.RuntimeTypeRegistry.GetConverter(typeof(double)).ConvertTo(
                typeDescriptorContext,
                cultureInfo,
                keyTime.Percent * PercentScale,
                destinationType);
            return $"{percent}%";
        }

        return RPF.RuntimeTypeRegistry.GetConverter(typeof(TimeSpan)).ConvertTo(
            typeDescriptorContext,
            cultureInfo,
            keyTime.TimeSpan,
            destinationType);
    }

    /// <summary>Creates a complete descriptor for one of the publicly constructible key time modes.</summary>
    /// <param name="keyTime">The key time to describe.</param>
    /// <returns>A descriptor of the public factory or property.</returns>
    private static InstanceDescriptor CreateDescriptor(KeyTime keyTime)
    {
        if (keyTime.Type == KeyTimeType.Percent)
        {
            return new(
                typeof(KeyTime).GetMethod(
                    nameof(KeyTime.FromPercent),
                    [typeof(double)]),
                new object[] { keyTime.Percent });
        }

        if (keyTime.Type == KeyTimeType.TimeSpan)
        {
            return new(
                typeof(KeyTime).GetMethod(
                    nameof(KeyTime.FromTimeSpan),
                    [typeof(TimeSpan)]),
                new object[] { keyTime.TimeSpan });
        }

        return new(
            typeof(KeyTime).GetProperty(keyTime.Type == KeyTimeType.Uniform ? nameof(KeyTime.Uniform) : nameof(KeyTime.Paced)),
            null);
    }
}
