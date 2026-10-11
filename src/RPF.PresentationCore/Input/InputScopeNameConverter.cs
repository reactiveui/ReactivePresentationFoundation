// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Converts a category name into an input scope name.</summary>
public class InputScopeNameConverter : TypeConverter
{
    /// <inheritdoc/>
    public override bool CanConvertFrom(ITypeDescriptorContext context, Type sourceType) => sourceType == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) =>
        destinationType == typeof(string) && context?.Instance is not null && context.Instance is InputScopeName;

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Matches the WPF public parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "Matches the WPF public parameter name.")]
    public override object ConvertFrom(ITypeDescriptorContext context, CultureInfo culture, object source) =>
        new InputScopeName { NameValue = ParseName(source) };

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType) =>
        destinationType == typeof(string) && value is InputScopeName name
            ? Enum.GetName(name.NameValue)
            : base.ConvertTo(context, culture, value, destinationType);

    /// <summary>Parses WPF's optional qualification and empty/default convention.</summary>
    /// <param name="value">The supplied converter value.</param>
    /// <returns>The parsed category.</returns>
    internal static InputScopeNameValue ParseName(object value)
    {
        if (value is not string text)
        {
            return InputScopeNameValue.Default;
        }

        var token = text.AsSpan().Trim();
        token = token[(token.LastIndexOf('.') + 1)..];
        return token.IsEmpty ? InputScopeNameValue.Default : Enum.Parse<InputScopeNameValue>(token);
    }
}
