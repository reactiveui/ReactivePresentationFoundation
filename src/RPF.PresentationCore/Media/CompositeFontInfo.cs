// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/FontFace/CompositeFontInfo.cs.
using System.Windows.Markup;

namespace System.Windows.Media;

/// <summary>The content of a composite font file: names, metrics, typeface definitions and family maps.</summary>
internal sealed class CompositeFontInfo
{
    /// <summary>The largest multiplier of the em that a composite font metric can have.</summary>
    internal const double GreatestMultiplierOfEm = 100;

    /// <summary>Gets the family names by language.</summary>
    internal Dictionary<XmlLanguage, string> FamilyNames { get; } = [];

    /// <summary>Gets the typeface definitions.</summary>
    internal FamilyTypefaceCollection Typefaces { get; } = new();

    /// <summary>Gets the family maps in lookup order.</summary>
    internal List<FontFamilyMap> Maps { get; } = [];

    /// <summary>Gets or sets the baseline in em units, or zero when the first family map decides.</summary>
    internal double Baseline { get; set; }

    /// <summary>Gets or sets the line spacing in em units, or zero when the first family map decides.</summary>
    internal double LineSpacing { get; set; }

    /// <summary>Gets the family name used to list the font: the English name, otherwise the first name.</summary>
    internal string PrimaryName
    {
        get
        {
            if (FamilyNames.TryGetValue(XmlLanguage.GetLanguage("en-US"), out var name))
            {
                return name;
            }

            using var names = FamilyNames.Values.GetEnumerator();
            return names.MoveNext() ? names.Current : string.Empty;
        }
    }

    /// <summary>Clamps and validates a metric that can be negative.</summary>
    /// <param name="propertyName">The property name used in a diagnostic.</param>
    /// <param name="value">The value, clamped to the greatest multiplier.</param>
    internal static void VerifyMultiplierOfEm(string propertyName, ref double value)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException($"'{propertyName}' property value cannot be NaN.");
        }

        value = Math.Clamp(value, -GreatestMultiplierOfEm, GreatestMultiplierOfEm);
    }

    /// <summary>Clamps and validates a metric that must be greater than zero.</summary>
    /// <param name="propertyName">The property name used in a diagnostic.</param>
    /// <param name="value">The value, clamped to the greatest multiplier.</param>
    internal static void VerifyPositiveMultiplierOfEm(string propertyName, ref double value)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException($"'{propertyName}' property value cannot be NaN.");
        }

        if (value > GreatestMultiplierOfEm)
        {
            value = GreatestMultiplierOfEm;
        }
        else if (value <= 0)
        {
            throw new ArgumentException($"'{propertyName}' property value must be greater than zero.");
        }
    }

    /// <summary>Clamps and validates a metric that must not be negative.</summary>
    /// <param name="propertyName">The property name used in a diagnostic.</param>
    /// <param name="value">The value, clamped to the greatest multiplier.</param>
    internal static void VerifyNonNegativeMultiplierOfEm(string propertyName, ref double value)
    {
        if (double.IsNaN(value))
        {
            throw new ArgumentException($"'{propertyName}' property value cannot be NaN.");
        }

        if (value > GreatestMultiplierOfEm)
        {
            value = GreatestMultiplierOfEm;
        }
        else if (value < 0)
        {
            throw new ArgumentException($"'{propertyName}' property value must be greater than or equal to zero.");
        }
    }
}
