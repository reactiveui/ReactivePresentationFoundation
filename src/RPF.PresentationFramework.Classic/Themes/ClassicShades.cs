// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Classic/Microsoft/Windows/Themes/ClassicBorderDecorator.cs.
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>
/// Derives the lighter and the darker shade of a control color the way the Classic theme does: the color is converted to hue,
/// lightness and saturation, its lightness is changed, and it is converted back. The arithmetic is single precision, as in WPF.
/// </summary>
internal static class ClassicShades
{
    /// <summary>The largest value of a color channel.</summary>
    private const float ChannelMax = 255.0F;

    /// <summary>The number of sectors the hue circle is divided into.</summary>
    private const float Sectors = 6;

    /// <summary>The sector where green is strongest, which is also the factor that doubles a value.</summary>
    private const float GreenSector = 2;

    /// <summary>The sector where a channel stops being at its strongest.</summary>
    private const float PlateauEnd = 3;

    /// <summary>The sector where blue is strongest.</summary>
    private const float BlueSector = 4;

    /// <summary>Half, the lightness at which the saturation formula changes.</summary>
    private const float Half = 0.5F;

    /// <summary>The share of its lightness a darker shade keeps.</summary>
    private const float DarkShare = 0.666F;

    /// <summary>Gets the lighter shade of a color: its lightness moved halfway to white.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The lighter shade.</returns>
    internal static Color Lighten(Color color)
    {
        var (hue, lightness, saturation) = ToHls(color);
        return ToColor(color.A, hue, (lightness + 1.0F) * Half, saturation);
    }

    /// <summary>Gets the darker shade of a color: two thirds of its lightness.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The darker shade.</returns>
    internal static Color Darken(Color color)
    {
        var (hue, lightness, saturation) = ToHls(color);
        return ToColor(color.A, hue, lightness * DarkShare, saturation);
    }

    /// <summary>Converts a color to hue, lightness and saturation, each between zero and one.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The hue, the lightness and the saturation; a gray has neither hue nor saturation.</returns>
    private static (float Hue, float Lightness, float Saturation) ToHls(Color color)
    {
        var red = color.R / ChannelMax;
        var green = color.G / ChannelMax;
        var blue = color.B / ChannelMax;
        var min = Math.Min(red, Math.Min(green, blue));
        var max = Math.Max(red, Math.Max(green, blue));
        var lightness = (min + max) / GreenSector;

        // The smallest channel is never above the largest, so this is the case of equal channels: a gray.
        if (min >= max)
        {
            return (0, lightness, 0);
        }

        var delta = max - min;
        var saturation = lightness <= Half ? delta / (min + max) : delta / (GreenSector - min - max);
        saturation = Math.Max(0.0F, Math.Min(saturation, 1.0F));
        var hue = SectorOf(red, green, blue, max, delta);
        if (hue < 0)
        {
            hue += Sectors;
        }

        return (hue / Sectors, lightness, saturation);
    }

    /// <summary>Gets the position of a color on the hue circle, in sectors from red.</summary>
    /// <param name="red">The red channel.</param>
    /// <param name="green">The green channel.</param>
    /// <param name="blue">The blue channel.</param>
    /// <param name="max">The strongest channel.</param>
    /// <param name="delta">The difference between the strongest and the weakest channel.</param>
    /// <returns>The position, which is negative between magenta and red.</returns>
    private static float SectorOf(float red, float green, float blue, float max, float delta)
    {
        // No channel is above the strongest one, so each comparison finds the channel that is the strongest.
        if (red >= max)
        {
            return (green - blue) / delta;
        }

        return green >= max ? GreenSector + ((blue - red) / delta) : BlueSector + ((red - green) / delta);
    }

    /// <summary>Converts hue, lightness and saturation back to a color.</summary>
    /// <param name="alpha">The alpha channel of the color.</param>
    /// <param name="hue">The hue.</param>
    /// <param name="lightness">The lightness.</param>
    /// <param name="saturation">The saturation.</param>
    /// <returns>The color; its channels are cut off, not rounded, as in WPF.</returns>
    private static Color ToColor(byte alpha, float hue, float lightness, float saturation)
    {
        // The saturation is never negative, so this is the case of no saturation: a gray.
        if (saturation <= 0)
        {
            var gray = (byte)(lightness * ChannelMax);
            return Color.FromArgb(alpha, gray, gray, gray);
        }

        var sector = (float)((hue - Math.Floor(hue)) * Sectors);
        var upper = lightness <= Half ? lightness * (1 + saturation) : lightness + saturation - (lightness * saturation);
        var lower = (GreenSector * lightness) - upper;
        return Color.FromArgb(
            alpha,
            (byte)(Channel(lower, upper, sector + GreenSector) * ChannelMax),
            (byte)(Channel(lower, upper, sector) * ChannelMax),
            (byte)(Channel(lower, upper, sector - GreenSector) * ChannelMax));
    }

    /// <summary>Gets the strength of a channel at a position on the hue circle.</summary>
    /// <param name="lower">The strength of the weakest channel.</param>
    /// <param name="upper">The strength of the strongest channel.</param>
    /// <param name="sector">The position, in sectors, at most one turn outside the circle.</param>
    /// <returns>The strength.</returns>
    private static float Channel(float lower, float upper, float sector)
    {
        if (sector < 0)
        {
            sector += Sectors;
        }
        else if (sector >= Sectors)
        {
            sector -= Sectors;
        }

        if (sector < 1)
        {
            return lower + ((upper - lower) * sector);
        }

        if (sector < PlateauEnd)
        {
            return upper;
        }

        return sector < BlueSector ? lower + ((upper - lower) * (BlueSector - sector)) : lower;
    }
}
