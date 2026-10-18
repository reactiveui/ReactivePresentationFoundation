// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 FamilyTypeface.cs and CompositeFontParser.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using MS.Internal.FontFace;

namespace System.Windows.Media;

#nullable disable

/// <summary>Specifies the details of one typeface supported by a font family.</summary>
[SuppressMessage("Design", "RCS1225", Justification = "The canonical WPF class supports public derivation.")]
public class FamilyTypeface : IDeviceFont, ITypefaceMetrics
{
    /// <summary>The largest absolute multiplier accepted by the composite-font parser.</summary>
    private const double GreatestMultiplierOfEm = 100;

    /// <summary>Stores the typeface slant.</summary>
    private FontStyle _style;

    /// <summary>Stores the typeface weight.</summary>
    private FontWeight _weight;

    /// <summary>Stores the typeface width.</summary>
    private FontStretch _stretch;

    /// <summary>Stores the device font's identifier.</summary>
    private string _deviceFontName;

    /// <summary>Stores the lazily allocated, instance-owned character metrics.</summary>
    private CharacterMetricsDictionary _characterMetrics;

    /// <summary>Gets or sets the typeface slant.</summary>
    public FontStyle Style
    {
        get => _style;
        set => _style = value;
    }

    /// <summary>Gets or sets the typeface weight.</summary>
    public FontWeight Weight
    {
        get => _weight;
        set => _weight = value;
    }

    /// <summary>Gets or sets the typeface width.</summary>
    public FontStretch Stretch
    {
        get => _stretch;
        set => _stretch = value;
    }

    /// <summary>Gets or sets the underline position, in em units relative to the baseline.</summary>
    public double UnderlinePosition
    {
        get => field;
        set
        {
            VerifyMultiplierOfEm(nameof(UnderlinePosition), ref value);
            field = value;
        }
    }

    /// <summary>Gets or sets the underline thickness in em units.</summary>
    public double UnderlineThickness
    {
        get => field;
        set
        {
            VerifyPositiveMultiplierOfEm(nameof(UnderlineThickness), ref value);
            field = value;
        }
    }

    /// <summary>Gets or sets the strikethrough position, in em units relative to the baseline.</summary>
    public double StrikethroughPosition
    {
        get => field;
        set
        {
            VerifyMultiplierOfEm(nameof(StrikethroughPosition), ref value);
            field = value;
        }
    }

    /// <summary>Gets or sets the strikethrough thickness in em units.</summary>
    public double StrikethroughThickness
    {
        get => field;
        set
        {
            VerifyPositiveMultiplierOfEm(nameof(StrikethroughThickness), ref value);
            field = value;
        }
    }

    /// <summary>Gets or sets the capital-letter height in em units.</summary>
    public double CapsHeight
    {
        get => field;
        set
        {
            VerifyPositiveMultiplierOfEm(nameof(CapsHeight), ref value);
            field = value;
        }
    }

    /// <summary>Gets or sets the lowercase x-height in em units.</summary>
    public double XHeight
    {
        get => field;
        set
        {
            VerifyPositiveMultiplierOfEm(nameof(XHeight), ref value);
            field = value;
        }
    }

    /// <summary>Gets a fresh collection of face names adjusted for style, weight and stretch.</summary>
    public IDictionary<XmlLanguage, string> AdjustedFaceNames =>
        FontDifferentiator.ConstructFaceNamesByStyleWeightStretch(_style, _weight, _stretch);

    /// <summary>Gets or sets the name or unique identifier of a device font.</summary>
    public string DeviceFontName
    {
        get => _deviceFontName;
        set => _deviceFontName = value;
    }

    /// <summary>Gets the character metrics owned by this device font.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public CharacterMetricsDictionary DeviceFontCharacterMetrics =>
        _characterMetrics ??= new CharacterMetricsDictionary();

    /// <summary>Gets the canonical nonsymbol classification of a family typeface.</summary>
    bool ITypefaceMetrics.Symbol => false;

    /// <summary>Gets the canonical absence of simulated styles.</summary>
    StyleSimulations ITypefaceMetrics.StyleSimulations => StyleSimulations.None;

    /// <summary>Gets the device font's identifier.</summary>
    string IDeviceFont.Name => _deviceFontName;

    /// <summary>Compares the style, weight and stretch of this typeface with another typeface.</summary>
    /// <param name="typeface">The typeface to compare.</param>
    /// <returns>Whether the other typeface is nonnull and has the same style, weight and stretch.</returns>
    public bool Equals(FamilyTypeface typeface) =>
        typeface is not null &&
        Style == typeface.Style &&
        Weight == typeface.Weight &&
        Stretch == typeface.Stretch;

    /// <inheritdoc/>
    [SuppressMessage("Naming", "SST1318", Justification = "Preserves the genuine WPF public parameter name.")]
    [SuppressMessage("Naming", "CA1725", Justification = "Preserves the genuine WPF public parameter name.")]
    public override bool Equals(object o) => Equals(o as FamilyTypeface);

    /// <inheritdoc/>
    [SuppressMessage(
        "Style",
        "SST1482",
        Justification = "Preserves the canonical mutable hash of style, weight and stretch.")]
    public override int GetHashCode() => _style.GetHashCode() ^ _weight.GetHashCode() ^ _stretch.GetHashCode();

    /// <summary>Checks the existing character-metrics storage without allocating a dictionary.</summary>
    /// <param name="unicodeScalar">The character code to look up.</param>
    /// <returns>Whether the dictionary contains nonnull metrics for the code.</returns>
    bool IDeviceFont.ContainsCharacter(int unicodeScalar) =>
        _characterMetrics?.GetValue(unicodeScalar) is not null;

    /// <summary>Computes canonical nonnegative integer advances for UTF-16 character codes.</summary>
    /// <param name="characterString">The character codes to measure.</param>
    /// <param name="characterLength">The number of character codes.</param>
    /// <param name="emSize">The font size used to scale em-relative metrics.</param>
    /// <param name="pAdvances">The destination advance widths.</param>
    [SuppressMessage(
        "Naming",
        "SST1305",
        Justification = "Preserves the genuine WPF internal interface parameter names emSize and pAdvances.")]
    unsafe void IDeviceFont.GetAdvanceWidths(char* characterString, int characterLength, double emSize, int* pAdvances)
    {
        for (var i = 0; i < characterLength; ++i)
        {
            var metrics = _characterMetrics.GetValue(characterString[i]);
            if (metrics is not null)
            {
                pAdvances[i] = Math.Max(
                    0,
                    (int)((metrics.BlackBoxWidth + metrics.LeftSideBearing + metrics.RightSideBearing) * emSize));
            }
            else
            {
                pAdvances[i] = 0;
            }
        }
    }

    /// <summary>Validates and clamps a signed em multiplier before assigning a metric.</summary>
    /// <param name="propertyName">The property named in a diagnostic.</param>
    /// <param name="value">The proposed metric, which may be clamped in place.</param>
    private static void VerifyMultiplierOfEm(string propertyName, ref double value)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException(FamilyTypefaceResources.Format(
                FamilyTypefaceResources.PropertyValueCannotBeNaN,
                propertyName));
        }

        if (value > GreatestMultiplierOfEm)
        {
            value = GreatestMultiplierOfEm;
        }
        else if (value < -GreatestMultiplierOfEm)
        {
            value = -GreatestMultiplierOfEm;
        }
    }

    /// <summary>Validates and clamps a strictly positive em multiplier before assigning a metric.</summary>
    /// <param name="propertyName">The property named in a diagnostic.</param>
    /// <param name="value">The proposed metric, which may be clamped in place.</param>
    private static void VerifyPositiveMultiplierOfEm(string propertyName, ref double value)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException(FamilyTypefaceResources.Format(
                FamilyTypefaceResources.PropertyValueCannotBeNaN,
                propertyName));
        }

        if (value > GreatestMultiplierOfEm)
        {
            value = GreatestMultiplierOfEm;
        }
        else if (value <= 0)
        {
            throw new ArgumentException(FamilyTypefaceResources.Format(
                FamilyTypefaceResources.PropertyMustBeGreaterThanZero,
                propertyName));
        }
    }
}
