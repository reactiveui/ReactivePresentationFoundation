// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Decides which style simulations a face needs to stand in for a requested weight and style.</summary>
internal static class SystemFontMatcher
{
    /// <summary>The lightest OpenType weight that counts as bold.</summary>
    private const int BoldThreshold = 600;

    /// <summary>Gets the simulations that make an installed face look like the requested style and weight.</summary>
    /// <param name="style">The requested style.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="face">The face chosen by the style matcher.</param>
    /// <returns>Bold simulation when a bold request is met by a lighter face, and italic simulation when an italic or oblique request is met by an upright face.</returns>
    internal static StyleSimulations GetSimulations(FontStyle style, FontWeight weight, SystemFontFace face) =>
        GetSimulations(style, weight, face.Weight, face.Style);

    /// <summary>Gets the simulations that make a face look like the requested style and weight.</summary>
    /// <param name="style">The requested style.</param>
    /// <param name="weight">The requested weight.</param>
    /// <param name="faceWeight">The weight of the face chosen by the style matcher.</param>
    /// <param name="faceStyle">The style of the face chosen by the style matcher.</param>
    /// <returns>Bold simulation when a bold request is met by a lighter face, and italic simulation when an italic or oblique request is met by an upright face.</returns>
    internal static StyleSimulations GetSimulations(FontStyle style, FontWeight weight, FontWeight faceWeight, FontStyle faceStyle)
    {
        var simulations = StyleSimulations.None;
        if (weight.ToOpenTypeWeight() >= BoldThreshold && faceWeight.ToOpenTypeWeight() < BoldThreshold)
        {
            simulations |= StyleSimulations.BoldSimulation;
        }

        if (style != FontStyles.Normal && faceStyle == FontStyles.Normal)
        {
            simulations |= StyleSimulations.ItalicSimulation;
        }

        return simulations;
    }
}
