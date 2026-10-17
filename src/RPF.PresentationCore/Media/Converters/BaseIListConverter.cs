// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows.Media.Converters;

#nullable disable annotations
/// <summary>Provides conversion between strings and typed lists.</summary>
public abstract class BaseIListConverter : TypeConverter
{
    /// <summary>Provides the canonical localized conversion and tokenization messages.</summary>
    internal static readonly System.Resources.ResourceManager Resources = new(typeof(BaseIListConverter));

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF parameter names.")]
    [SuppressMessage("Style", "SST1318", Justification = "Preserves the canonical WPF parameter names.")]
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t) => t == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(string);

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF parameter names.")]
    [SuppressMessage("Style", "SST1318", Justification = "Preserves the canonical WPF parameter names.")]
    public override object ConvertFrom(ITypeDescriptorContext td, CultureInfo ci, object value)
    {
        if (value is null)
        {
            throw GetConvertFromException(value);
        }

        if (value is not string text)
        {
            throw new ArgumentException(string.Format(CultureInfo.CurrentCulture, Resources.GetString("General_BadType", CultureInfo.CurrentUICulture)!, "ConvertFrom"), nameof(value));
        }

        return ConvertFromCore(td, ci, text);
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType) =>
        destinationType is not null ? ConvertToCore(context, culture, value, destinationType) : base.ConvertTo(context, culture, value, destinationType!);

    /// <summary>Converts text into the corresponding typed list.</summary>
    /// <param name="td">The conversion context.</param>
    /// <param name="ci">The conversion culture.</param>
    /// <param name="value">The text to convert.</param>
    /// <returns>The converted typed list.</returns>
    internal abstract object ConvertFromCore(ITypeDescriptorContext td, CultureInfo ci, string value);

    /// <summary>Converts a compatible typed list into text.</summary>
    /// <param name="context">The conversion context.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <param name="value">The typed list to convert.</param>
    /// <param name="destinationType">The requested destination type.</param>
    /// <returns>The converted text.</returns>
    internal abstract object ConvertToCore(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType);
}
