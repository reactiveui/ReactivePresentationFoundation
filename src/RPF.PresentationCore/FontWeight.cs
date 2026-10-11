// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Portions adapted from .NET WPF, licensed to the .NET Foundation under the MIT license.
#nullable disable
namespace System.Windows;

/// <summary>Describes a font's OpenType weight.</summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "SST2302", Justification = "The canonical FontWeight has relational operators without IComparable.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "SST1318", Justification = "Preserve the canonical explicit IFormattable parameter names.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "SST1471", Justification = "These named OpenType weight mappings directly implement the standard weight table.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "CA1066", Justification = "The canonical FontWeight implements IFormattable only.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "PSH1014", Justification = "The canonical public struct has no IsReadOnlyAttribute.")]
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Compatibility", "SST1460", Justification = "Canonical public members have no IsReadOnlyAttribute.")]
[System.ComponentModel.TypeConverter(typeof(FontWeightConverter))]
[Localizability(LocalizationCategory.None)]
public struct FontWeight : IFormattable
{
    /// <summary>Defines the normal OpenType weight.</summary>
    internal const int NormalWeight = 400;

    /// <summary>Defines the bold OpenType weight.</summary>
    internal const int BoldWeight = 700;

    /// <summary>Defines the maximum OpenType weight.</summary>
    private const int MaximumWeight = 999;

    /// <summary>Stores the OpenType weight offset from normal, so zero initializes normal.</summary>
    private readonly int _weight;

    /// <summary>Initializes a new instance of the <see cref="FontWeight"/> struct.</summary>
    /// <param name="weight">The OpenType weight value.</param>
    private FontWeight(int weight) => _weight = weight - NormalWeight;

    /// <summary>Creates an OpenType weight.</summary>
    /// <param name="weightValue">The weight between 1 and 999.</param>
    /// <returns>The font weight.</returns>
    public static FontWeight FromOpenTypeWeight(int weightValue)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(weightValue, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(weightValue, MaximumWeight);
        return new(weightValue);
    }

    /// <summary>Compares two weights by their numerical difference.</summary>
    /// <param name="left">The first font weight.</param>
    /// <param name="right">The second font weight.</param>
    /// <returns>The first weight minus the second weight.</returns>
    public static int Compare(FontWeight left, FontWeight right) => left._weight - right._weight;

    /// <summary>Tests whether the first weight is less than the second weight.</summary>
    /// <param name="left">The first font weight.</param>
    /// <param name="right">The second font weight.</param>
    /// <returns>Whether the first weight is smaller.</returns>
    public static bool operator <(FontWeight left, FontWeight right) => Compare(left, right) < 0;

    /// <summary>Tests whether the first weight is at most the second weight.</summary>
    /// <param name="left">The first font weight.</param>
    /// <param name="right">The second font weight.</param>
    /// <returns>Whether the first weight is smaller or equal.</returns>
    public static bool operator <=(FontWeight left, FontWeight right) => Compare(left, right) <= 0;

    /// <summary>Tests whether the first weight is greater than the second weight.</summary>
    /// <param name="left">The first font weight.</param>
    /// <param name="right">The second font weight.</param>
    /// <returns>Whether the first weight is greater.</returns>
    public static bool operator >(FontWeight left, FontWeight right) => Compare(left, right) > 0;

    /// <summary>Tests whether the first weight is at least the second weight.</summary>
    /// <param name="left">The first font weight.</param>
    /// <param name="right">The second font weight.</param>
    /// <returns>Whether the first weight is greater or equal.</returns>
    public static bool operator >=(FontWeight left, FontWeight right) => Compare(left, right) >= 0;

    /// <summary>Tests whether two font weights are equal.</summary>
    /// <param name="left">The first font weight.</param>
    /// <param name="right">The second font weight.</param>
    /// <returns>Whether the weights are equal.</returns>
    public static bool operator ==(FontWeight left, FontWeight right) => Compare(left, right) == 0;

    /// <summary>Tests whether two font weights differ.</summary>
    /// <param name="left">The first font weight.</param>
    /// <param name="right">The second font weight.</param>
    /// <returns>Whether the weights differ.</returns>
    public static bool operator !=(FontWeight left, FontWeight right) => Compare(left, right) != 0;

    /// <summary>Returns the OpenType weight.</summary>
    /// <returns>The numerical weight.</returns>
    public int ToOpenTypeWeight() => _weight + NormalWeight;

    /// <summary>Tests whether this font weight equals another font weight.</summary>
    /// <param name="obj">The font weight to compare.</param>
    /// <returns>Whether the font weights are equal.</returns>
    public bool Equals(FontWeight obj) => this == obj;

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is FontWeight weight && this == weight;

    /// <inheritdoc/>
    public override int GetHashCode() => ToOpenTypeWeight();

    /// <inheritdoc/>
    public override string ToString() => ConvertToString(null);

    /// <inheritdoc/>
    string IFormattable.ToString(string format, IFormatProvider provider) => ConvertToString(provider);

    /// <summary>Formats a known name or the numerical OpenType weight.</summary>
    /// <param name="provider">The provider used to format numerical weights.</param>
    /// <returns>The font weight text.</returns>
    private string ConvertToString(IFormatProvider provider) => ToOpenTypeWeight() switch
    {
        100 => "Thin",
        200 => "ExtraLight",
        300 => "Light",
        NormalWeight => "Normal",
        500 => "Medium",
        600 => "SemiBold",
        BoldWeight => "Bold",
        800 => "ExtraBold",
        900 => "Black",
        950 => "ExtraBlack",
        var weight => weight.ToString(provider),
    };
}
