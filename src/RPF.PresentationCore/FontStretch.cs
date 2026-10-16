// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable

namespace System.Windows;

/// <summary>Describes an OpenType font width.</summary>
[System.ComponentModel.TypeConverter(typeof(FontStretchConverter))]
[Localizability(LocalizationCategory.None)]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1066", Justification = "WPF's canonical contract implements only IFormattable.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1014", Justification = "WPF's canonical struct is not readonly.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2302", Justification = "WPF exposes static Compare without IComparable.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "SST1460", Justification = "Preserve the canonical non-readonly member metadata.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "SST1318", Justification = "The canonical explicit interface parameter is named provider.")]
public struct FontStretch : IFormattable
{
    /// <summary>Defines the regular OpenType width.</summary>
    private const int NormalWidth = 5;

    /// <summary>Defines the largest OpenType width.</summary>
    private const int MaximumWidth = 9;

    /// <summary>Stores stretch.</summary>
    private readonly int _stretch;

    /// <summary>Initializes a new instance of the <see cref = "FontStretch"/> struct.</summary>
    /// <param name = "stretch">The stretch value.</param>
    private FontStretch(int stretch) => _stretch = stretch - NormalWidth;

    /// <summary>Creates a font width.</summary>
    /// <param name = "stretchValue">The width between 1 and 9.</param>
    /// <returns>The font stretch.</returns>
    public static FontStretch FromOpenTypeStretch(int stretchValue)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(stretchValue, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(stretchValue, MaximumWidth);
        return new(stretchValue);
    }

    /// <summary>Compares the widths of two font stretches.</summary>
    /// <param name="left">The first stretch.</param>
    /// <param name="right">The second stretch.</param>
    /// <returns>The first width minus the second width.</returns>
    public static int Compare(FontStretch left, FontStretch right) => left._stretch - right._stretch;

    /// <summary>Determines whether the first width is smaller.</summary>
    /// <param name="left">The first stretch.</param>
    /// <param name="right">The second stretch.</param>
    /// <returns>Whether the first width is smaller.</returns>
    public static bool operator <(FontStretch left, FontStretch right) => Compare(left, right) < 0;

    /// <summary>Determines whether the first width is smaller or equal.</summary>
    /// <param name="left">The first stretch.</param>
    /// <param name="right">The second stretch.</param>
    /// <returns>Whether the first width is smaller or equal.</returns>
    public static bool operator <=(FontStretch left, FontStretch right) => Compare(left, right) <= 0;

    /// <summary>Determines whether the first width is larger.</summary>
    /// <param name="left">The first stretch.</param>
    /// <param name="right">The second stretch.</param>
    /// <returns>Whether the first width is larger.</returns>
    public static bool operator >(FontStretch left, FontStretch right) => Compare(left, right) > 0;

    /// <summary>Determines whether the first width is larger or equal.</summary>
    /// <param name="left">The first stretch.</param>
    /// <param name="right">The second stretch.</param>
    /// <returns>Whether the first width is larger or equal.</returns>
    public static bool operator >=(FontStretch left, FontStretch right) => Compare(left, right) >= 0;

    /// <summary>Determines whether two widths are equal.</summary>
    /// <param name="left">The first stretch.</param>
    /// <param name="right">The second stretch.</param>
    /// <returns>Whether the widths are equal.</returns>
    public static bool operator ==(FontStretch left, FontStretch right) => Compare(left, right) == 0;

    /// <summary>Determines whether two widths differ.</summary>
    /// <param name="left">The first stretch.</param>
    /// <param name="right">The second stretch.</param>
    /// <returns>Whether the widths differ.</returns>
    public static bool operator !=(FontStretch left, FontStretch right) => Compare(left, right) != 0;

    /// <summary>Returns the OpenType font width.</summary>
    /// <returns>The width value.</returns>
    public int ToOpenTypeStretch() => _stretch + NormalWidth;

    /// <summary>Determines whether this stretch equals another stretch.</summary>
    /// <param name="obj">The stretch to compare.</param>
    /// <returns>Whether the widths are equal.</returns>
    public bool Equals(FontStretch obj) => this == obj;

    /// <inheritdoc/>
    public override bool Equals(object obj) => obj is FontStretch other && this == other;

    /// <inheritdoc/>
    public override int GetHashCode() => ToOpenTypeStretch();

    /// <inheritdoc/>
    public override string ToString() => FontStretches.GetName(ToOpenTypeStretch());

    /// <inheritdoc/>
    string IFormattable.ToString(string format, IFormatProvider provider) => ToString();
}
