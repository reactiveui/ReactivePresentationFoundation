// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using RPF.Platform.MacOS;

namespace RPF.Platform.Tests;

/// <summary>Checks the color arithmetic of the macOS palette, which needs no Cocoa APIs.</summary>
public sealed class MacPaletteTests
{
    /// <summary>A shade moves toward white or black by its amount and is opaque.</summary>
    /// <param name="amount">The amount.</param>
    /// <param name="lighter">The lighter shade.</param>
    /// <param name="darker">The darker shade.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, "#FF0064C8", "#FF0064C8")]
    [Arguments(0.5, "#FF80B2E4", "#FF003264")]
    [Arguments(1, "#FFFFFFFF", "#FF000000")]
    public async Task ShadesMoveTowardWhiteAndBlack(double amount, string lighter, string darker)
    {
        var sample = Parse("#FF0064C8");
        await Assert.That(MacPalette.Lighten(sample, amount)).IsEqualTo(Parse(lighter));
        await Assert.That(MacPalette.Darken(sample, amount)).IsEqualTo(Parse(darker));
    }

    /// <summary>A translucent color is blended with its background, because the system colors of WPF are opaque.</summary>
    /// <param name="color">The color.</param>
    /// <param name="background">The background.</param>
    /// <param name="expected">The opaque color.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("#33000000", "#FFFFFFFF", "#FFCCCCCC")]
    [Arguments("#FF0064C8", "#FFFFFFFF", "#FF0064C8")]
    [Arguments("#00000000", "#FF0064C8", "#FF0064C8")]
    public async Task TranslucentColorsAreFlattened(string color, string background, string expected) =>
        await Assert.That(MacPalette.Flatten(Parse(color), Parse(background))).IsEqualTo(Parse(expected));

    /// <summary>Channels outside the range, which wide gamut colors have, are clamped.</summary>
    /// <param name="value">The channel.</param>
    /// <param name="expected">The byte.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(-0.2, 0)]
    [Arguments(0, 0)]
    [Arguments(0.5, 128)]
    [Arguments(1, 255)]
    [Arguments(1.3, 255)]
    public async Task ChannelsAreClamped(double value, int expected) => await Assert.That((int)MacPalette.ToByte(value)).IsEqualTo(expected);

    /// <summary>Reads a color.</summary>
    /// <param name="text">The hexadecimal color.</param>
    /// <returns>The color.</returns>
    private static Color Parse(string text) => (Color)ColorConverter.ConvertFromString(text)!;
}
