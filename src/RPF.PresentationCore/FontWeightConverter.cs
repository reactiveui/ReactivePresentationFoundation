// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace System.Windows;

#nullable disable annotations
/// <summary>Converts font weights to and from text and serialization descriptors.</summary>
public sealed class FontWeightConverter : TypeConverter
{
    /// <summary>The OpenType thin weight.</summary>
    private const int ThinWeight = 100;

    /// <summary>The OpenType extra light weight.</summary>
    private const int ExtraLightWeight = 200;

    /// <summary>The OpenType light weight.</summary>
    private const int LightWeight = 300;

    /// <summary>The OpenType medium weight.</summary>
    private const int MediumWeight = 500;

    /// <summary>The OpenType semibold weight.</summary>
    private const int SemiBoldWeight = 600;

    /// <summary>The OpenType extra bold weight.</summary>
    private const int ExtraBoldWeight = 800;

    /// <summary>The OpenType black weight.</summary>
    private const int BlackWeight = 900;

    /// <summary>The OpenType extra black weight.</summary>
    private const int ExtraBlackWeight = 950;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the canonical WPF parameter names.")]
    [SuppressMessage("Style", "SST1318", Justification = "Preserves the canonical WPF parameter names.")]
    public override bool CanConvertFrom(ITypeDescriptorContext td, Type t) => t == typeof(string);

    /// <inheritdoc/>
    public override bool CanConvertTo(ITypeDescriptorContext context, Type destinationType) => destinationType == typeof(InstanceDescriptor) || base.CanConvertTo(context, destinationType);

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
            throw new ArgumentException("The object passed to 'ConvertFrom' is not a valid type.", nameof(value));
        }

        var weight = GetKnownWeight(text);
        if (weight != 0 || int.TryParse(text, NumberStyles.Integer, ci, out weight))
        {
            return FontWeight.FromOpenTypeWeight(weight);
        }

        throw new FormatException("Token is not valid.");
    }

    /// <inheritdoc/>
    public override object ConvertTo(ITypeDescriptorContext context, CultureInfo culture, object value, Type destinationType)
    {
        if (destinationType is not null && value is FontWeight weight)
        {
            if (destinationType == typeof(string))
            {
                return weight.ToOpenTypeWeight() switch
                {
                    ThinWeight => "Thin",
                    ExtraLightWeight => "ExtraLight",
                    LightWeight => "Light",
                    FontWeight.NormalWeight => "Normal",
                    MediumWeight => "Medium",
                    SemiBoldWeight => "SemiBold",
                    FontWeight.BoldWeight => "Bold",
                    ExtraBoldWeight => "ExtraBold",
                    BlackWeight => "Black",
                    ExtraBlackWeight => "ExtraBlack",
                    var number => number.ToString(culture),
                };
            }

            if (destinationType == typeof(InstanceDescriptor))
            {
                return new InstanceDescriptor(typeof(FontWeight).GetMethod(nameof(FontWeight.FromOpenTypeWeight), [typeof(int)])!, new object[] { weight.ToOpenTypeWeight() });
            }
        }

        return base.ConvertTo(context, culture, value, destinationType!);
    }

    /// <summary>Resolves a standard weight name without trimming it.</summary>
    /// <param name="text">The weight name.</param>
    /// <returns>The corresponding OpenType weight, or zero for an unknown name.</returns>
    private static int GetKnownWeight(string text) => text.ToUpperInvariant() switch
    {
        "THIN" => ThinWeight,
        "EXTRALIGHT" or "ULTRALIGHT" => ExtraLightWeight,
        "LIGHT" => LightWeight,
        "NORMAL" or "REGULAR" => FontWeight.NormalWeight,
        "MEDIUM" => MediumWeight,
        "DEMIBOLD" or "SEMIBOLD" => SemiBoldWeight,
        "BOLD" => FontWeight.BoldWeight,
        "EXTRABOLD" or "ULTRABOLD" => ExtraBoldWeight,
        "BLACK" or "HEAVY" => BlackWeight,
        "EXTRABLACK" or "ULTRABLACK" => ExtraBlackWeight,
        _ => 0,
    };
}
