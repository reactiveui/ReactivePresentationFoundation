// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations
/// <summary>Converts culture-delimited text to and from string collections.</summary>
public class StringCollectionConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <inheritdoc/>
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object value)
    {
        if (value is string text)
        {
            string trimmed = text.Trim();
            if (trimmed.Length == 0)
            {
                return null;
            }

            char separator = ',';
            if (culture is not null)
            {
                separator = culture.TextInfo.ListSeparator[0];
            }

            StringCollection collection = new();
            collection.AddRange(trimmed.Split(separator));

            return collection;
        }

        return base.ConvertFrom(context, culture, value);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is StringCollection collection && destinationType == typeof(string))
        {
            char separator = ',';
            if (culture is not null)
            {
                separator = culture.TextInfo.ListSeparator[0];
            }

            StringBuilder builder = new();
            for (int index = 0; index < collection.Count; index++)
            {
                if (index != 0)
                {
                    _ = builder.Append(separator);
                }

                _ = builder.Append(collection[index]);
            }

            return builder.ToString();
        }

        return base.ConvertTo(context, culture, value, destinationType);
    }
}
