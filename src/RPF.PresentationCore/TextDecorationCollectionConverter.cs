// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from WPF's TextDecorationCollectionConverter.cs, licensed to the .NET
// Foundation under one or more agreements and distributed under the MIT license.
// The original source is retained in validation/COHORTS.md (cohort TextDecorationConverterParityV994); license: third-party/dotnet-wpf/LICENSE.TXT.
#nullable disable
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Resources;

namespace System.Windows;

/// <summary>Converts strings to collections of predefined text decorations.</summary>
public sealed class TextDecorationCollectionConverter : TypeConverter
{
    /// <summary>The overline parser flag.</summary>
    private const byte OverlineFlag = 1;

    /// <summary>The baseline parser flag.</summary>
    private const byte BaselineFlag = 2;

    /// <summary>The underline parser flag.</summary>
    private const byte UnderlineFlag = 4;

    /// <summary>The strikethrough parser flag.</summary>
    private const byte StrikethroughFlag = 8;

    /// <summary>Provides localized conversion and collection error messages.</summary>
    private static readonly ResourceManager Resources = new("System.Windows.TextDecorationCollectionConverter", typeof(TextDecorationCollectionConverter).Assembly);

    /// <summary>Parses comma-separated, case-insensitive decoration names, or an empty collection represented by None.</summary>
    /// <param name="text">The decoration names to parse.</param>
    /// <returns>The parsed collection, or null when <paramref name="text"/> is null.</returns>
    [SuppressMessage("Design", "SST2306", Justification = "Preserves the canonical WPF null-input return value.")]
    public static new TextDecorationCollection ConvertFromString(string text)
    {
        if (text is null)
        {
            return null;
        }

        string trimmed = text.Trim();
        if (trimmed.Length == 0 || trimmed.Equals("None", StringComparison.OrdinalIgnoreCase))
        {
            return new();
        }

        string[] segments = trimmed.Split(',');
        TextDecorationCollection result = new(segments.Length);
        byte matched = 0;
        foreach (string segment in segments)
        {
            string decoration = segment.Trim();
            TextDecoration item = ParseDecoration(decoration, matched, text, out byte flag);
            result.Add(item);
            matched |= flag;
        }

        return result;
    }

    /// <inheritdoc />
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(InstanceDescriptor);

    /// <inheritdoc />
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc />
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF parameter name.")]
    [SuppressMessage("Style", "SST1318", Justification = "Preserves the canonical WPF parameter name.")]
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object input)
    {
        if (input is null)
        {
            throw GetConvertFromException(input);
        }

        if (input is not string value)
        {
            throw new ArgumentException(FormatResource("General_BadType", "ConvertFrom"), nameof(input));
        }

        return ConvertFromString(value);
    }

    /// <inheritdoc />
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        return destinationType == typeof(InstanceDescriptor) && value is IEnumerable<TextDecoration>
            ? new InstanceDescriptor(typeof(TextDecorationCollection).GetConstructor([typeof(IEnumerable<TextDecoration>)]), new[] { value })
            : base.ConvertTo(context, culture, value, destinationType);
    }

    /// <summary>Formats a localized resource using the current culture.</summary>
    /// <param name="name">The resource name.</param>
    /// <param name="value">The resource format argument.</param>
    /// <returns>The formatted resource string.</returns>
    internal static string FormatResource(string name, object value) => string.Format(CultureInfo.CurrentCulture, Resources.GetString(name, CultureInfo.CurrentUICulture), value);

    /// <summary>Resolves an unmatched decoration name and its parser flag.</summary>
    /// <param name="decoration">The trimmed decoration name.</param>
    /// <param name="matched">The flags already encountered.</param>
    /// <param name="text">The original input for error reporting.</param>
    /// <param name="flag">The resolved decoration flag.</param>
    /// <returns>The predefined decoration.</returns>
    private static TextDecoration ParseDecoration(string decoration, byte matched, string text, out byte flag)
    {
        if (decoration.Equals("Overline", StringComparison.OrdinalIgnoreCase) && (matched & OverlineFlag) == 0)
        {
            flag = OverlineFlag;
            return TextDecorations.OverLine[0];
        }

        if (decoration.Equals("Baseline", StringComparison.OrdinalIgnoreCase) && (matched & BaselineFlag) == 0)
        {
            flag = BaselineFlag;
            return TextDecorations.Baseline[0];
        }

        if (decoration.Equals("Underline", StringComparison.OrdinalIgnoreCase) && (matched & UnderlineFlag) == 0)
        {
            flag = UnderlineFlag;
            return TextDecorations.Underline[0];
        }

        if (decoration.Equals("Strikethrough", StringComparison.OrdinalIgnoreCase) && (matched & StrikethroughFlag) == 0)
        {
            flag = StrikethroughFlag;
            return TextDecorations.Strikethrough[0];
        }

        throw new ArgumentException(FormatResource("InvalidTextDecorationCollectionString", text));
    }
}
