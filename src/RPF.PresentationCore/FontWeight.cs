// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes a font's OpenType weight.</summary>
[System.ComponentModel.TypeConverter("System.Windows.FontWeightConverter")]
public readonly record struct FontWeight
{
    /// <summary>Defines the normal OpenType weight.</summary>
    internal const int NormalWeight = 400;

    /// <summary>Defines the bold OpenType weight.</summary>
    internal const int BoldWeight = 700;

    /// <summary>Defines the maximum OpenType weight.</summary>
    private const int MaximumWeight = 999;

    /// <summary>Stores weight.</summary>
    private readonly int _weight;

    /// <summary>Initializes a new instance of the <see cref = "FontWeight"/> struct.</summary>
    /// <param name = "weight">The weight value.</param>
    private FontWeight(int weight) => _weight = weight;

    /// <summary>Creates an OpenType weight.</summary>
    /// <param name = "weightValue">The weight between 1 and 999.</param>
    /// <returns>The font weight.</returns>
    public static FontWeight FromOpenTypeWeight(int weightValue)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(weightValue, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(weightValue, MaximumWeight);
        return weightValue == NormalWeight ? default : new(weightValue);
    }

    /// <summary>Returns the OpenType weight.</summary>
    /// <returns>The numerical weight.</returns>
    public int ToOpenTypeWeight() => _weight == 0 ? NormalWeight : _weight;

    /// <inheritdoc/>
    public override string ToString() => ToOpenTypeWeight() switch
    {
        BoldWeight => "Bold",
        NormalWeight => "Normal",
        var weight => weight.ToString(Globalization.CultureInfo.InvariantCulture)
    };
}
