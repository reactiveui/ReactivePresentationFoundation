// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 FontDifferentiator.cs:
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Globalization;
using System.Text;
using System.Windows;

namespace MS.Internal.FontFace;

#nullable disable

/// <summary>Constructs the canonical English face name from style, weight and stretch.</summary>
internal static class FontDifferentiator
{
    /// <summary>Returns a fresh dictionary containing the canonical English face name.</summary>
    /// <param name="style">The slant of the font.</param>
    /// <param name="weight">The weight of the font.</param>
    /// <param name="stretch">The width of the font.</param>
    /// <returns>A mutable dictionary containing one en-US name.</returns>
    internal static IDictionary<XmlLanguage, string> ConstructFaceNamesByStyleWeightStretch(
        FontStyle style,
        FontWeight weight,
        FontStretch stretch)
    {
        var faceName = BuildFaceName(style, weight, stretch);
        return new Dictionary<XmlLanguage, string>(1)
        {
            { XmlLanguage.GetLanguage("en-us"), faceName },
        };
    }

    /// <summary>Combines nonnormal stretch, weight and style names in canonical order.</summary>
    /// <param name="fontStyle">The slant of the font.</param>
    /// <param name="fontWeight">The weight of the font.</param>
    /// <param name="fontStretch">The width of the font.</param>
    /// <returns>The face name, or Regular when every differentiator is normal.</returns>
    private static string BuildFaceName(FontStyle fontStyle, FontWeight fontWeight, FontStretch fontStretch)
    {
        string parsedStyleName = null;
        string parsedWeightName = null;
        string parsedStretchName = null;
        if (fontWeight != FontWeights.Normal)
        {
            parsedWeightName = ((IFormattable)fontWeight).ToString(null, CultureInfo.InvariantCulture);
        }

        if (fontStretch != FontStretches.Normal)
        {
            parsedStretchName = ((IFormattable)fontStretch).ToString(null, CultureInfo.InvariantCulture);
        }

        if (fontStyle != FontStyles.Normal)
        {
            parsedStyleName = ((IFormattable)fontStyle).ToString(null, CultureInfo.InvariantCulture);
        }

        return CombineFaceNames(parsedStyleName, parsedWeightName, parsedStretchName);
    }

    /// <summary>Appends differentiators in the canonical stretch, weight, style order.</summary>
    /// <param name="parsedStyleName">The nonnormal style name, or null.</param>
    /// <param name="parsedWeightName">The nonnormal weight name, or null.</param>
    /// <param name="parsedStretchName">The nonnormal stretch name, or null.</param>
    /// <returns>The combined face name with the Regular fallback.</returns>
    private static string CombineFaceNames(string parsedStyleName, string parsedWeightName, string parsedStretchName)
    {
        // The canonical initial capacity fits Regular without growth.
        var faceNameBuilder = new StringBuilder("Regular".Length);
        if (parsedStretchName is not null)
        {
            _ = faceNameBuilder.Append(parsedStretchName);
        }

        if (parsedWeightName is not null)
        {
            if (faceNameBuilder.Length > 0)
            {
                _ = faceNameBuilder.Append(' ');
            }

            _ = faceNameBuilder.Append(parsedWeightName);
        }

        if (parsedStyleName is not null)
        {
            if (faceNameBuilder.Length > 0)
            {
                _ = faceNameBuilder.Append(' ');
            }

            _ = faceNameBuilder.Append(parsedStyleName);
        }

        if (faceNameBuilder.Length == 0)
        {
            _ = faceNameBuilder.Append("Regular");
        }

        return faceNameBuilder.ToString();
    }
}
