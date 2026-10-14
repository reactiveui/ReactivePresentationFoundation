// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Selects a visible brush for default toggle indicators.</summary>
internal static class ToggleIndicatorPalette
{
    /// <summary>The minimum contrast ratio for a default toggle indicator.</summary>
    private const double MinimumContrastRatio = 3;

    /// <summary>The opaque channel maximum.</summary>
    private const byte OpaqueAlpha = byte.MaxValue;

    /// <summary>The channel value used to normalize sRGB colors.</summary>
    private const double MaximumChannelValue = byte.MaxValue;

    /// <summary>The threshold for the linear sRGB conversion.</summary>
    private const double LinearChannelThreshold = 0.04045;

    /// <summary>The divisor for the low sRGB conversion branch.</summary>
    private const double LinearChannelDivisor = 12.92;

    /// <summary>The offset for the high sRGB conversion branch.</summary>
    private const double LinearChannelOffset = 0.055;

    /// <summary>The scale for the high sRGB conversion branch.</summary>
    private const double LinearChannelScale = 1.055;

    /// <summary>The exponent for the high sRGB conversion branch.</summary>
    private const double LinearChannelExponent = 2.4;

    /// <summary>The relative luminance weight for red.</summary>
    private const double RedLuminanceWeight = 0.2126;

    /// <summary>The relative luminance weight for green.</summary>
    private const double GreenLuminanceWeight = 0.7152;

    /// <summary>The relative luminance weight for blue.</summary>
    private const double BlueLuminanceWeight = 0.0722;

    /// <summary>The contrast-ratio luminance offset.</summary>
    private const double ContrastLuminanceOffset = 0.05;

    /// <summary>The opaque black indicator brush.</summary>
    private static readonly Brush BlackIndicatorBrush = RPF.Presentation.FrozenBrushes.Create(Colors.Black);

    /// <summary>The opaque white indicator brush.</summary>
    private static readonly Brush WhiteIndicatorBrush = RPF.Presentation.FrozenBrushes.Create(Colors.White);

    /// <summary>Returns the foreground brush when it contrasts with the background.</summary>
    /// <param name="foreground">The label foreground brush.</param>
    /// <param name="background">The indicator background brush.</param>
    /// <returns>A brush with sufficient contrast when the colors are opaque solids.</returns>
    internal static Brush Select(Brush foreground, Brush? background)
    {
        if (foreground is not SolidColorBrush solidForeground ||
            background is not SolidColorBrush solidBackground ||
            solidForeground.Opacity < 1 ||
            solidBackground.Opacity < 1 ||
            solidForeground.Color.A != OpaqueAlpha ||
            solidBackground.Color.A != OpaqueAlpha)
        {
            return foreground;
        }

        var backgroundLuminance = RelativeLuminance(solidBackground.Color);
        var foregroundLuminance = RelativeLuminance(solidForeground.Color);
        if (ContrastRatio(foregroundLuminance, backgroundLuminance) >= MinimumContrastRatio)
        {
            return foreground;
        }

        var blackContrast = ContrastRatio(0, backgroundLuminance);
        var whiteContrast = ContrastRatio(1, backgroundLuminance);
        return blackContrast >= whiteContrast ? BlackIndicatorBrush : WhiteIndicatorBrush;
    }

    /// <summary>Computes relative luminance from an opaque sRGB color.</summary>
    /// <param name="color">The color to measure.</param>
    /// <returns>The relative luminance.</returns>
    private static double RelativeLuminance(Color color)
    {
        var red = LinearizeChannel(color.R);
        var green = LinearizeChannel(color.G);
        var blue = LinearizeChannel(color.B);
        return (red * RedLuminanceWeight) + (green * GreenLuminanceWeight) + (blue * BlueLuminanceWeight);
    }

    /// <summary>Converts an sRGB channel to linear light.</summary>
    /// <param name="channel">The channel value.</param>
    /// <returns>The linear channel value.</returns>
    private static double LinearizeChannel(byte channel)
    {
        var normalized = channel / MaximumChannelValue;
        return normalized <= LinearChannelThreshold
            ? normalized / LinearChannelDivisor
            : Math.Pow((normalized + LinearChannelOffset) / LinearChannelScale, LinearChannelExponent);
    }

    /// <summary>Computes the contrast ratio between two relative luminance values.</summary>
    /// <param name="firstLuminance">The first luminance.</param>
    /// <param name="secondLuminance">The second luminance.</param>
    /// <returns>The contrast ratio.</returns>
    private static double ContrastRatio(double firstLuminance, double secondLuminance)
    {
        var lighter = Math.Max(firstLuminance, secondLuminance);
        var darker = Math.Min(firstLuminance, secondLuminance);
        return (lighter + ContrastLuminanceOffset) / (darker + ContrastLuminanceOffset);
    }
}
