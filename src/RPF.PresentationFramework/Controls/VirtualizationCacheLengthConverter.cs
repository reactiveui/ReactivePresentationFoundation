// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from validation/VirtualizationCacheLengthParityV253/Upstream/VirtualizationCacheLengthConverter.cs.
// See validation/VirtualizationCacheLengthParityV253/README.md and validation/VirtualizationCacheLengthParityV253/Upstream/LICENSE.TXT.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

#nullable disable annotations
namespace System.Windows.Controls;

/// <summary>Converts values to and from virtualization cache lengths.</summary>
public class VirtualizationCacheLengthConverter : TypeConverter
{
    /// <summary>The number of cache length components.</summary>
    private const int ComponentCount = 2;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF public override parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves the canonical WPF public override parameter names.")]
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType) =>
        Type.GetTypeCode(sourceType) is TypeCode.String or TypeCode.Decimal or TypeCode.Single or TypeCode.Double or
            TypeCode.Int16 or TypeCode.Int32 or TypeCode.Int64 or TypeCode.UInt16 or TypeCode.UInt32 or TypeCode.UInt64;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF public override parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves the canonical WPF public override parameter names.")]
    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType) =>
        destinationType == typeof(InstanceDescriptor) || destinationType == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF public override parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves the canonical WPF public override parameter names.")]
    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object source)
    {
        if (source is string text)
        {
            return FromString(text, cultureInfo);
        }

        if (source is not null)
        {
            return new VirtualizationCacheLength(Convert.ToDouble(source, cultureInfo));
        }

        throw GetConvertFromException(source);
    }

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF public override parameter names.")]
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves the canonical WPF public override parameter names.")]
    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        if (value is VirtualizationCacheLength length)
        {
            if (destinationType == typeof(string))
            {
                return ToString(length, cultureInfo);
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                var constructor = typeof(VirtualizationCacheLength).GetConstructor([typeof(double), typeof(VirtualizationCacheLengthUnit)]);
                return new InstanceDescriptor(constructor, new object[] { length.CacheBeforeViewport, length.CacheAfterViewport });
            }
        }

        throw GetConvertToException(value, destinationType);
    }

    /// <summary>Formats a cache length using the specified numeric culture.</summary>
    /// <param name="cacheLength">The cache length.</param>
    /// <param name="cultureInfo">The numeric culture.</param>
    /// <returns>The formatted cache length.</returns>
    internal static string ToString(VirtualizationCacheLength cacheLength, CultureInfo cultureInfo)
    {
        var separator = GetListSeparator(cultureInfo);
        return string.Create(cultureInfo, stackalloc char[128], $"{cacheLength.CacheBeforeViewport}{separator}{cacheLength.CacheAfterViewport}");
    }

    /// <summary>Parses one or two delimited cache lengths.</summary>
    /// <param name="s">The input text.</param>
    /// <param name="cultureInfo">The numeric culture.</param>
    /// <returns>The parsed cache length.</returns>
    internal static VirtualizationCacheLength FromString(string s, CultureInfo cultureInfo)
    {
        var separator = GetListSeparator(cultureInfo);
        var index = 0;
        SkipWhitespace(s, ref index);
        var lengths = new double[ComponentCount];
        var count = 0;
        while (index < s.Length)
        {
            var token = ReadToken(s, separator, ref index);
            if (count == lengths.Length)
            {
                throw new FormatException($"'{s}' value is not valid. It must contain one or two delimited Lengths.");
            }

            lengths[count] = double.Parse(token, cultureInfo);
            count++;
        }

        return count switch
        {
            1 => new VirtualizationCacheLength(lengths[0]),
            ComponentCount => new VirtualizationCacheLength(lengths[0], lengths[1]),
            _ => throw new FormatException($"'{s}' value is not valid. It must contain one or two delimited Lengths."),
        };
    }

    /// <summary>Gets the separator that does not conflict with the decimal separator.</summary>
    /// <param name="cultureInfo">The numeric culture.</param>
    /// <returns>The numeric list separator.</returns>
    private static char GetListSeparator(CultureInfo cultureInfo) =>
        NumberFormatInfo.GetInstance(cultureInfo).NumberDecimalSeparator.StartsWith(',') ? ';' : ',';

    /// <summary>Skips whitespace before a token.</summary>
    /// <param name="text">The input text.</param>
    /// <param name="index">The current character position.</param>
    private static void SkipWhitespace(string text, ref int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }
    }

    /// <summary>Reads a token and validates its following separator.</summary>
    /// <param name="text">The input text.</param>
    /// <param name="separator">The numeric list separator.</param>
    /// <param name="index">The current character position.</param>
    /// <returns>The current token.</returns>
    private static string ReadToken(string text, char separator, ref int index)
    {
        var start = index;
        while (index < text.Length && !char.IsWhiteSpace(text[index]) && text[index] != separator)
        {
            index++;
        }

        var end = index;
        var separatorCount = ReadSeparators(text, separator, ref index);
        if ((separatorCount > 0 && index == text.Length) || end == start)
        {
            throw EmptyToken(text, index);
        }

        return text[start..end];
    }

    /// <summary>Consumes whitespace and separators following a token.</summary>
    /// <param name="text">The input text.</param>
    /// <param name="separator">The numeric list separator.</param>
    /// <param name="index">The current character position.</param>
    /// <returns>The number of separators consumed.</returns>
    private static int ReadSeparators(string text, char separator, ref int index)
    {
        var separatorCount = 0;
        while (index < text.Length)
        {
            if (text[index] == separator)
            {
                separatorCount++;
                index++;
                if (separatorCount > 1)
                {
                    throw EmptyToken(text, index);
                }
            }
            else if (char.IsWhiteSpace(text[index]))
            {
                index++;
            }
            else
            {
                break;
            }
        }

        return separatorCount;
    }

    /// <summary>Creates the canonical empty token error.</summary>
    /// <param name="text">The input text.</param>
    /// <param name="index">The character position after the separator.</param>
    /// <returns>The tokenization error.</returns>
    private static InvalidOperationException EmptyToken(string text, int index) =>
        new(string.Create(CultureInfo.CurrentCulture, $"Empty token encountered at position {index} while parsing '{text}'."));
}
#nullable restore annotations
