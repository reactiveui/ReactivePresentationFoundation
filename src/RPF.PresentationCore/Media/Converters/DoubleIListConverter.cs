// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Text;

namespace System.Windows.Media.Converters;

#nullable disable annotations
/// <summary>Converts double lists to and from space-separated text.</summary>
public sealed class DoubleIListConverter : BaseIListConverter
{
    /// <summary>The maximum initial capacity estimated from the input text.</summary>
    private const int MaximumInitialCapacity = 256;

    /// <summary>The estimated number of characters per item including its separator.</summary>
    private const int EstimatedCharCountPerItem = 6;

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1419", Justification = "Preserves the canonical WPF final method metadata.")]
    internal sealed override object ConvertFromCore(ITypeDescriptorContext td, CultureInfo ci, string value)
    {
        var tokenizer = new IListConverterTokens(value);
        var list = new List<double>(Math.Min(MaximumInitialCapacity, (value.Length / EstimatedCharCountPerItem) + 1));
        while (tokenizer.Next(out var token))
        {
            list.Add(Convert.ToDouble(token, ci));
        }

        return list;
    }

    /// <inheritdoc/>
    internal override object ConvertToCore(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (value is not IList<double> list)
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

            _ = builder.Append(list[i].ToString(culture));
        }

        return builder.ToString();
    }
}
