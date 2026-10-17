// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace System.Windows.Media.Converters;

#nullable disable annotations
/// <summary>Converts Point lists to and from space-separated text.</summary>
public sealed class PointIListConverter : BaseIListConverter
{
    /// <summary>The maximum initial capacity estimated from the input text.</summary>
    private const int MaximumInitialCapacity = 256;

    /// <summary>The estimated number of characters per item including its separator.</summary>
    private const int EstimatedCharCountPerItem = 12;

    /// <summary>Converts each point using the canonical point conversion rules.</summary>
    private readonly PointConverter _converter = new();

    /// <inheritdoc/>
    internal override object ConvertFromCore(ITypeDescriptorContext td, CultureInfo ci, string value)
    {
        var tokenizer = new IListConverterTokens(value);
        var list = new List<Point>(Math.Min(MaximumInitialCapacity, (value.Length / EstimatedCharCountPerItem) + 1));
        while (tokenizer.Next(out var token))
        {
            list.Add((Point)_converter.ConvertFrom(td, ci, token));
        }

        return list;
    }

    /// <inheritdoc/>
    internal override object ConvertToCore(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (value is not IList<Point> list)
        {
            throw GetConvertToException(value, destinationType);
        }

        var builder = new StringBuilder(EstimatedCharCountPerItem * list.Count);
        for (var i = 0; i < list.Count; i++)
        {
            if (i > 0)
            {
                _ = builder.Append(' ');
            }

            _ = builder.Append((string)_converter.ConvertTo(context, culture, list[i], typeof(string)));
        }

        return builder.ToString();
    }
}
