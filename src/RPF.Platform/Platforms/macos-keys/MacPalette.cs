// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform.MacOS;

/// <summary>Derives the WPF colors that macOS has no color of its own for.</summary>
internal static class MacPalette
{
    /// <summary>The highest value of a color channel.</summary>
    private const double ChannelMaximum = 255;

    /// <summary>Adds white to a color, which gives the lighter accent shades.</summary>
    /// <param name="color">The opaque color.</param>
    /// <param name="amount">The share of white from zero to one.</param>
    /// <returns>The opaque lighter color.</returns>
    internal static Color Lighten(Color color, double amount) => Color.FromRgb(
        Mix(color.R, byte.MaxValue, amount),
        Mix(color.G, byte.MaxValue, amount),
        Mix(color.B, byte.MaxValue, amount));

    /// <summary>Adds black to a color, which gives the darker accent shades.</summary>
    /// <param name="color">The opaque color.</param>
    /// <param name="amount">The share of black from zero to one.</param>
    /// <returns>The opaque darker color.</returns>
    internal static Color Darken(Color color, double amount) => Color.FromRgb(Mix(color.R, 0, amount), Mix(color.G, 0, amount), Mix(color.B, 0, amount));

    /// <summary>Draws a translucent label color over its background, because every WPF system color is opaque.</summary>
    /// <param name="color">The color with its opacity.</param>
    /// <param name="background">The opaque background.</param>
    /// <returns>The opaque visible color.</returns>
    internal static Color Flatten(Color color, Color background)
    {
        var amount = color.A / ChannelMaximum;
        return Color.FromRgb(Mix(background.R, color.R, amount), Mix(background.G, color.G, amount), Mix(background.B, color.B, amount));
    }

    /// <summary>Converts a channel of AppKit, which can lie outside the range of sRGB, to a byte.</summary>
    /// <param name="value">The channel, nominally from zero to one.</param>
    /// <returns>The nearest byte.</returns>
    internal static byte ToByte(double value) => (byte)Math.Round(Math.Clamp(value, 0, 1) * ChannelMaximum, MidpointRounding.AwayFromZero);

    /// <summary>Mixes two channels.</summary>
    /// <param name="from">The channel at an amount of zero.</param>
    /// <param name="to">The channel at an amount of one.</param>
    /// <param name="amount">The amount.</param>
    /// <returns>The mixed channel.</returns>
    private static byte Mix(byte from, byte to, double amount) => (byte)Math.Round(from + ((to - from) * amount), MidpointRounding.AwayFromZero);
}
