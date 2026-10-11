// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;

namespace System.Xaml.Replacements;

/// <summary>Converts round-trip date and offset representations.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812", Justification = "XamlValueConverter instantiates this canonical internal converter through reflection.")]
internal sealed class DateTimeOffsetConverter2 : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(string) ||
         destinationType == typeof(InstanceDescriptor) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value) => value is string text ? DateTimeOffset.Parse(
        text.Trim(),
        culture ?? CultureInfo.CurrentCulture,
        DateTimeStyles.None) : base.ConvertFrom(context, culture, value);

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (value is DateTimeOffset date)
        {
            if (destinationType == typeof(string))
            {
                return date.ToString("O", culture ?? CultureInfo.CurrentCulture);
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                return new InstanceDescriptor(
                    typeof(DateTimeOffset).GetConstructor([typeof(int), typeof(int), typeof(int), typeof(int), typeof(int), typeof(int),
                     typeof(int), typeof(TimeSpan)]),
                    new object[] { date.Year, date.Month, date.Day, date.Hour, date.Minute, date.Second, date.Millisecond, date.Offset },
                    true);
            }
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }
}
