// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows;

#nullable disable annotations
/// <summary>Provides conversion behavior for dialog results.</summary>
public class DialogResultConverter : TypeConverter
{
    /// <summary>Returns whether conversion from a type is supported.</summary>
    /// <param name="typeDescriptorContext">The format context.</param>
    /// <param name="sourceType">The source type.</param>
    /// <returns>Always <see langword="false"/>.</returns>
    [SuppressMessage("Style", "SST1318:Parameter names should match base declaration", Justification = "Parameter names match the canonical WPF public contract.")]
    [SuppressMessage("Style", "CA1725:Parameter names should match base declaration", Justification = "Parameter names match the canonical WPF public contract.")]
    public override bool CanConvertFrom(ITypeDescriptorContext typeDescriptorContext, Type sourceType) => false;

    /// <summary>Returns whether conversion to a type is supported.</summary>
    /// <param name="typeDescriptorContext">The format context.</param>
    /// <param name="destinationType">The destination type.</param>
    /// <returns>Always <see langword="false"/>.</returns>
    [SuppressMessage("Style", "SST1318:Parameter names should match base declaration", Justification = "Parameter names match the canonical WPF public contract.")]
    [SuppressMessage("Style", "CA1725:Parameter names should match base declaration", Justification = "Parameter names match the canonical WPF public contract.")]
    public override bool CanConvertTo(ITypeDescriptorContext typeDescriptorContext, Type destinationType) => false;

    /// <summary>Rejects conversion from a value.</summary>
    /// <param name="typeDescriptorContext">The format context.</param>
    /// <param name="cultureInfo">The culture information.</param>
    /// <param name="source">The source value.</param>
    /// <returns>This method always throws.</returns>
    /// <exception cref="InvalidOperationException">Dialog results cannot be set in markup.</exception>
    [SuppressMessage("Style", "SST1318:Parameter names should match base declaration", Justification = "Parameter names match the canonical WPF public contract.")]
    [SuppressMessage("Style", "CA1725:Parameter names should match base declaration", Justification = "Parameter names match the canonical WPF public contract.")]
    public override object ConvertFrom(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object source) =>
        throw new InvalidOperationException("DialogResult property cannot be set in markup or serialized to string.");

    /// <summary>Rejects conversion to another type.</summary>
    /// <param name="typeDescriptorContext">The format context.</param>
    /// <param name="cultureInfo">The culture information.</param>
    /// <param name="value">The value to convert.</param>
    /// <param name="destinationType">The destination type.</param>
    /// <returns>This method always throws.</returns>
    /// <exception cref="InvalidOperationException">Dialog results cannot be serialized to a string.</exception>
    [SuppressMessage("Style", "SST1318:Parameter names should match base declaration", Justification = "Parameter names match the canonical WPF public contract.")]
    [SuppressMessage("Style", "CA1725:Parameter names should match base declaration", Justification = "Parameter names match the canonical WPF public contract.")]
    public override object ConvertTo(ITypeDescriptorContext typeDescriptorContext, CultureInfo cultureInfo, object value, Type destinationType) =>
        throw new InvalidOperationException("DialogResult property cannot be set in markup or serialized to string.");
}
#nullable restore annotations
