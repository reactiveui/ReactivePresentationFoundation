// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace System.Windows.Media.Converters;

#nullable disable annotations
/// <summary>Converts bool lists to and from space-separated text.</summary>
public sealed class BoolIListConverter : BaseIListConverter
{
    /// <summary>The maximum initial capacity estimated from the input text.</summary>
    private const int MaximumInitialCapacity = 256;

    /// <summary>The estimated number of characters per item including its separator.</summary>
    private const int EstimatedCharCountPerItem = 2;

    /// <inheritdoc/>
    internal override object ConvertFromCore(ITypeDescriptorContext td, CultureInfo ci, string value)
    {
        var tokenizer = new IListConverterTokens(value);
        var list = new List<bool>(Math.Min(MaximumInitialCapacity, (value.Length / EstimatedCharCountPerItem) + 1));
        while (tokenizer.Next(out var token))
        {
            list.Add(Convert.ToInt32(token, ci) != 0);
        }

        return list;
    }

    /// <inheritdoc/>
    internal override object ConvertToCore(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (value is not IList<bool> list)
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

            _ = builder.Append(list[i] ? 1 : 0);
        }

        return builder.ToString();
    }
}
