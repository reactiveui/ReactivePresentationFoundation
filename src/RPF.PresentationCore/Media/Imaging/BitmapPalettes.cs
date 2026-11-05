// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Imaging;

/// <summary>Provides the predefined, immutable color palettes for indexed bitmaps.</summary>
/// <remarks>Each palette is cached for the process and belongs to the dispatcher of the thread that first requests it.</remarks>
public static class BitmapPalettes
{
    /// <summary>The number of entries in the black-and-white palette.</summary>
    private const int BlackAndWhiteColorCount = 2;

    /// <summary>The number of entries in the four-shade gray palette.</summary>
    private const int Gray4ColorCount = 4;

    /// <summary>The number of entries in the 16-shade gray palette.</summary>
    private const int Gray16ColorCount = 16;

    /// <summary>The maximum number of entries in an indexed palette.</summary>
    private const int MaximumColorCount = 256;

    /// <summary>The number of levels per channel in the eight-color cube.</summary>
    private const int Halftone8ChannelLevels = 2;

    /// <summary>The number of levels per channel in the 27-color cube.</summary>
    private const int Halftone27ChannelLevels = 3;

    /// <summary>The number of levels per channel in the 64-color cube.</summary>
    private const int Halftone64ChannelLevels = 4;

    /// <summary>The number of levels per channel in the 125-color cube.</summary>
    private const int Halftone125ChannelLevels = 5;

    /// <summary>The number of levels per channel in the 216-color cube.</summary>
    private const int Halftone216ChannelLevels = 6;

    /// <summary>The number of red and blue levels in the 252-color cube.</summary>
    private const int Halftone252RedBlueLevels = 6;

    /// <summary>The number of green levels in the 252-color cube.</summary>
    private const int Halftone252GreenLevels = 7;

    /// <summary>The number of red and green levels in the 256-color cube.</summary>
    private const int Halftone256RedGreenLevels = 8;

    /// <summary>The number of blue levels in the 256-color cube.</summary>
    private const int Halftone256BlueLevels = 4;

    /// <summary>The channel value of opaque silver.</summary>
    private const byte SilverChannelValue = 192;

    /// <summary>The nonzero channel value of the remaining system colors.</summary>
    private const byte SystemChannelValue = 128;

    /// <summary>The scale used to round exact half-channel values upward.</summary>
    private const int MidpointScale = 2;

    /// <summary>The system colors appended to selected halftone cubes, with silver first.</summary>
    private static readonly Color[] s_systemColors =
    [
        Color.FromRgb(SilverChannelValue, SilverChannelValue, SilverChannelValue),
        Color.FromRgb(SystemChannelValue, SystemChannelValue, SystemChannelValue),
        Color.FromRgb(SystemChannelValue, 0, 0),
        Color.FromRgb(0, SystemChannelValue, 0),
        Color.FromRgb(0, 0, SystemChannelValue),
        Color.FromRgb(SystemChannelValue, SystemChannelValue, 0),
        Color.FromRgb(SystemChannelValue, 0, SystemChannelValue),
        Color.FromRgb(0, SystemChannelValue, SystemChannelValue),
    ];

    /// <summary>Caches the two black-and-white palettes independently.</summary>
    private static readonly PalettePair s_blackAndWhite = new(static _ => CreateGrayPalette(BlackAndWhiteColorCount));

    /// <summary>Caches the two four-shade gray palettes independently.</summary>
    private static readonly PalettePair s_gray4 = new(static _ => CreateGrayPalette(Gray4ColorCount));

    /// <summary>Caches the two 16-shade gray palettes independently.</summary>
    private static readonly PalettePair s_gray16 = new(static _ => CreateGrayPalette(Gray16ColorCount));

    /// <summary>Caches the two 256-shade gray palettes independently.</summary>
    private static readonly PalettePair s_gray256 = new(static _ => CreateGrayPalette(MaximumColorCount));

    /// <summary>Caches the two eight-color halftone palettes independently.</summary>
    private static readonly PalettePair s_halftone8 = new(static transparent =>
        CreateHalftonePalette(Halftone8ChannelLevels, Halftone8ChannelLevels, Halftone8ChannelLevels, s_systemColors.Length, transparent));

    /// <summary>Caches the two 27-color halftone palettes independently.</summary>
    private static readonly PalettePair s_halftone27 = new(static transparent =>
        CreateHalftonePalette(Halftone27ChannelLevels, Halftone27ChannelLevels, Halftone27ChannelLevels, 1, transparent));

    /// <summary>Caches the two 64-color halftone palettes independently.</summary>
    private static readonly PalettePair s_halftone64 = new(static transparent =>
        CreateHalftonePalette(Halftone64ChannelLevels, Halftone64ChannelLevels, Halftone64ChannelLevels, s_systemColors.Length, transparent));

    /// <summary>Caches the two 125-color halftone palettes independently.</summary>
    private static readonly PalettePair s_halftone125 = new(static transparent =>
        CreateHalftonePalette(Halftone125ChannelLevels, Halftone125ChannelLevels, Halftone125ChannelLevels, 1, transparent));

    /// <summary>Caches the halftone palettes shared by the web palette properties.</summary>
    private static readonly PalettePair s_halftone216 = new(static transparent =>
        CreateHalftonePalette(Halftone216ChannelLevels, Halftone216ChannelLevels, Halftone216ChannelLevels, s_systemColors.Length, transparent));

    /// <summary>Caches the two 252-color halftone palettes independently.</summary>
    private static readonly PalettePair s_halftone252 = new(static transparent =>
        CreateHalftonePalette(Halftone252RedBlueLevels, Halftone252GreenLevels, Halftone252RedBlueLevels, 0, transparent));

    /// <summary>Caches the two 256-color halftone palettes independently.</summary>
    private static readonly PalettePair s_halftone256 = new(static transparent =>
        CreateHalftonePalette(Halftone256RedGreenLevels, Halftone256RedGreenLevels, Halftone256BlueLevels, 0, transparent));

    /// <summary>Gets the palette containing opaque black and white.</summary>
    public static BitmapPalette BlackAndWhite => s_blackAndWhite.Opaque;

    /// <summary>Gets a separate black-and-white palette containing the same opaque colors.</summary>
    public static BitmapPalette BlackAndWhiteTransparent => s_blackAndWhite.Transparent;

    /// <summary>Gets the palette containing 16 evenly spaced, opaque shades of gray.</summary>
    public static BitmapPalette Gray16 => s_gray16.Opaque;

    /// <summary>Gets a separate 16-shade gray palette containing the same opaque colors.</summary>
    public static BitmapPalette Gray16Transparent => s_gray16.Transparent;

    /// <summary>Gets the palette containing every opaque, eight-bit shade of gray.</summary>
    public static BitmapPalette Gray256 => s_gray256.Opaque;

    /// <summary>Gets a separate 256-shade gray palette containing the same opaque colors.</summary>
    public static BitmapPalette Gray256Transparent => s_gray256.Transparent;

    /// <summary>Gets the palette containing four evenly spaced, opaque shades of gray.</summary>
    public static BitmapPalette Gray4 => s_gray4.Opaque;

    /// <summary>Gets a separate four-shade gray palette containing the same opaque colors.</summary>
    public static BitmapPalette Gray4Transparent => s_gray4.Transparent;

    /// <summary>Gets the 125-color RGB cube followed by opaque silver.</summary>
    public static BitmapPalette Halftone125 => s_halftone125.Opaque;

    /// <summary>Gets the 125-color RGB cube followed by silver and transparent black.</summary>
    public static BitmapPalette Halftone125Transparent => s_halftone125.Transparent;

    /// <summary>Gets the 216-color RGB cube followed by eight opaque system colors.</summary>
    public static BitmapPalette Halftone216 => s_halftone216.Opaque;

    /// <summary>Gets the 216-color RGB cube followed by eight system colors and transparent black.</summary>
    public static BitmapPalette Halftone216Transparent => s_halftone216.Transparent;

    /// <summary>Gets the RGB cube with six red, seven green, and six blue levels.</summary>
    public static BitmapPalette Halftone252 => s_halftone252.Opaque;

    /// <summary>Gets the 252-color RGB cube followed by transparent black.</summary>
    public static BitmapPalette Halftone252Transparent => s_halftone252.Transparent;

    /// <summary>Gets the RGB cube with eight red, eight green, and four blue levels.</summary>
    public static BitmapPalette Halftone256 => s_halftone256.Opaque;

    /// <summary>Gets the 256-color RGB cube with its final white entry replaced by transparent black.</summary>
    public static BitmapPalette Halftone256Transparent => s_halftone256.Transparent;

    /// <summary>Gets the 27-color RGB cube followed by opaque silver.</summary>
    public static BitmapPalette Halftone27 => s_halftone27.Opaque;

    /// <summary>Gets the 27-color RGB cube followed by silver and transparent black.</summary>
    public static BitmapPalette Halftone27Transparent => s_halftone27.Transparent;

    /// <summary>Gets the 64-color RGB cube followed by eight opaque system colors.</summary>
    public static BitmapPalette Halftone64 => s_halftone64.Opaque;

    /// <summary>Gets the 64-color RGB cube followed by eight system colors and transparent black.</summary>
    public static BitmapPalette Halftone64Transparent => s_halftone64.Transparent;

    /// <summary>Gets the eight-color RGB cube followed by eight opaque system colors.</summary>
    public static BitmapPalette Halftone8 => s_halftone8.Opaque;

    /// <summary>Gets the eight-color RGB cube followed by eight system colors and transparent black.</summary>
    public static BitmapPalette Halftone8Transparent => s_halftone8.Transparent;

    /// <summary>Gets the same cached palette as Halftone216.</summary>
    public static BitmapPalette WebPalette => Halftone216;

    /// <summary>Gets the same cached palette as Halftone216Transparent.</summary>
    public static BitmapPalette WebPaletteTransparent => Halftone216Transparent;

    /// <summary>Creates a palette of evenly spaced, opaque gray shades.</summary>
    /// <param name="count">The number of gray shades.</param>
    /// <returns>The gray palette.</returns>
    private static BitmapPalette CreateGrayPalette(int count)
    {
        var colors = new Color[count];
        for (var index = 0; index < count; index++)
        {
            var channel = GetChannelLevel(index, count);
            colors[index] = Color.FromRgb(channel, channel, channel);
        }

        return new(colors);
    }

    /// <summary>Creates an RGB cube palette with optional system colors and transparency.</summary>
    /// <param name="redCount">The number of red levels.</param>
    /// <param name="greenCount">The number of green levels.</param>
    /// <param name="blueCount">The number of blue levels.</param>
    /// <param name="systemColorCount">The number of system colors to append.</param>
    /// <param name="transparent">Whether to include transparent black.</param>
    /// <returns>The halftone palette.</returns>
    private static BitmapPalette CreateHalftonePalette(int redCount, int greenCount, int blueCount, int systemColorCount, bool transparent)
    {
        var opaqueCount = (redCount * greenCount * blueCount) + systemColorCount;
        var colors = new Color[Math.Min(MaximumColorCount, opaqueCount + (transparent ? 1 : 0))];
        var index = 0;
        for (var red = 0; red < redCount; red++)
        {
            for (var green = 0; green < greenCount; green++)
            {
                for (var blue = 0; blue < blueCount; blue++)
                {
                    colors[index] = Color.FromRgb(GetChannelLevel(red, redCount), GetChannelLevel(green, greenCount), GetChannelLevel(blue, blueCount));
                    index++;
                }
            }
        }

        for (var systemIndex = 0; systemIndex < systemColorCount; systemIndex++)
        {
            colors[index] = s_systemColors[systemIndex];
            index++;
        }

        if (transparent)
        {
            // A full 256-entry cube replaces its final entry instead of exceeding the palette limit.
            colors[^1] = Color.FromArgb(0, 0, 0, 0);
        }

        return new(colors);
    }

    /// <summary>Rounds an evenly spaced channel level to the nearest byte, rounding halves upward.</summary>
    /// <param name="index">The zero-based level index.</param>
    /// <param name="count">The number of levels, including zero and 255.</param>
    /// <returns>The channel value.</returns>
    private static byte GetChannelLevel(int index, int count) => (byte)(((MidpointScale * byte.MaxValue * index) + count - 1) / (MidpointScale * (count - 1)));

    /// <summary>Caches each palette variant independently so each captures its first caller's dispatcher.</summary>
    private sealed class PalettePair
    {
        /// <summary>Stores the independently initialized opaque palette.</summary>
        private readonly Lazy<BitmapPalette> _opaque;

        /// <summary>Stores the independently initialized transparent variant.</summary>
        private readonly Lazy<BitmapPalette> _transparent;

        /// <summary>Initializes a new instance of the <see cref="PalettePair"/> class.</summary>
        /// <param name="factory">The factory selecting opaque or transparent palette contents.</param>
        internal PalettePair(Func<bool, BitmapPalette> factory)
        {
            _opaque = new(() => factory(false));
            _transparent = new(() => factory(true));
        }

        /// <summary>Gets the process-wide opaque palette.</summary>
        internal BitmapPalette Opaque => _opaque.Value;

        /// <summary>Gets the process-wide transparent variant.</summary>
        internal BitmapPalette Transparent => _transparent.Value;
    }
}
