// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
namespace System.Windows.Markup;

/// <summary>Provides the type conversion contract for template resource keys.</summary>
public sealed class TemplateKeyConverter : TypeConverter
{
    /// <summary>Determines whether a value of the specified type can be converted to a template key.</summary>
    /// <param name="context">The descriptor context.</param>
    /// <param name="sourceType">The source type.</param>
    /// <returns>Always <see langword="false"/>.</returns>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => false;

    /// <summary>Determines whether a template key can be converted to the specified type.</summary>
    /// <param name="context">The descriptor context.</param>
    /// <param name="destinationType">The destination type.</param>
    /// <returns>Always <see langword="false"/>.</returns>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => false;

    /// <summary>Reports that converting the specified source to a template key is unsupported.</summary>
    /// <param name="context">The descriptor context.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <param name="source">The source value.</param>
    /// <returns>This method does not return a value.</returns>
    /// <exception cref="NotSupportedException">The conversion is unsupported.</exception>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "The canonical WPF parameter name is source.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The canonical WPF parameter name is source.")]
    public override object ConvertFrom(ITypeDescriptorContext context, Globalization.CultureInfo culture, object source) => throw GetConvertFromException(source);

    /// <summary>Reports that converting a template key to the specified type is unsupported.</summary>
    /// <param name="context">The descriptor context.</param>
    /// <param name="culture">The conversion culture.</param>
    /// <param name="value">The value to convert.</param>
    /// <param name="destinationType">The destination type.</param>
    /// <returns>This method does not return a value.</returns>
    /// <exception cref="NotSupportedException">The conversion is unsupported.</exception>
    /// <exception cref="NullReferenceException"><paramref name="destinationType"/> is <see langword="null"/>.</exception>
    public override object ConvertTo(ITypeDescriptorContext context, Globalization.CultureInfo culture, object value, Type destinationType) => throw GetConvertToException(value, destinationType);
}
