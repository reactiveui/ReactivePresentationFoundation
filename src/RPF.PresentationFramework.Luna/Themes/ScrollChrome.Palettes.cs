// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Luna/Microsoft/Windows/Themes/ScrollChrome.cs.
using System.Windows;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <content>The colors of the three color schemes.</content>
public sealed partial class ScrollChrome
{
    /// <summary>The number of bits the red part of a color is shifted by.</summary>
    private const int RedShift = 16;

    /// <summary>The number of bits the green part of a color is shifted by.</summary>
    private const int GreenShift = 8;

    /// <summary>Half, which runs a gradient down the middle.</summary>
    private const double Half = 0.5;

    /// <summary>The fill of a disabled chrome.</summary>
    private static readonly Brush DisabledFill =
        Gradient(default, new(1, 1), (Rgb(0xF7F7F7), 0), (Rgb(0xF0F0F0), 0.3), (Rgb(0xECECEC), 0.6), (Rgb(0xE3E3E3), 1));

    /// <summary>The glyph of a disabled chrome.</summary>
    private static readonly Brush DisabledGlyph = Solid(Rgb(0xC9C9C2));

    /// <summary>The shadow of the lines of a disabled gripper.</summary>
    private static readonly Brush DisabledGripperShadow = Solid(Rgb(0xB9B9B2));

    /// <summary>The inner line of the frame of a disabled chrome.</summary>
    private static readonly Pen DisabledInnerBorder = CreatePen(Solid(Rgb(0xE8E8DF)));

    /// <summary>The shadow of a disabled chrome.</summary>
    private static readonly Pen DisabledShadow = ShadowPen(Color.FromArgb(0x00, 0xCC, 0xCC, 0xBA), Rgb(0xCCCCBA), Rgb(0xC4C4AF));

    /// <summary>The white outer line of the frame.</summary>
    private static readonly Pen WhiteBorder = CreatePen(Solid(Colors.White));

    /// <summary>The fills of a vertical thumb in the blue color scheme.</summary>
    private static readonly States<Brush> BlueThumbFill = new(
        Gradient(default, new(1, 0), (Rgb(0xC9D8FC), 0), (Rgb(0xC2D3FC), 0.65), (Rgb(0xB6CDFB), 1)),
        Gradient(default, new(1, 0), (Rgb(0xDAE9FF), 0), (Rgb(0xD4E6FF), 0.65), (Rgb(0xCAE0FF), 1)),
        Gradient(default, new(1, 0), (Rgb(0xA8BEF5), 0), (Rgb(0xA1BDFA), 0.65), (Rgb(0x98B0EE), 1)));

    /// <summary>The fills of a vertical thumb in the olive color scheme.</summary>
    private static readonly States<Brush> OliveThumbFill = new(
        Gradient(default, new(1, 0), (Rgb(0xA2B38D), 0), (Rgb(0xA5B78E), 0.25), (Rgb(0xA5B78E), 0.4), (Rgb(0x95A775), .82)),
        Gradient(default, new(1, 0), (Rgb(0xCAD7A7), 0), (Rgb(0xCBD9A9), 0.25), (Rgb(0xCBD9A9), 0.4), (Rgb(0xC3D096), .82)),
        Gradient(default, new(1, 0), (Rgb(0x92A47A), 0), (Rgb(0x9AAD80), 0.25), (Rgb(0x9AAD80), 0.4), (Rgb(0x95AA72), 0.8)));

    /// <summary>The fills of a vertical thumb in the silver color scheme.</summary>
    private static readonly States<Brush> SilverThumbFill = new(
        Gradient(default, new(1, 0), (Colors.White, 0), (Rgb(0xE9E9EE), 0.25), (Rgb(0xE9E9EE), 0.4), (Rgb(0xDBDBE6), 0.6), (Rgb(0xC7C8D6), 0.9)),
        Gradient(default, new(1, 0), (Colors.White, 0.18), (Rgb(0xECEDF4), 0.3), (Rgb(0xECEDF4), 0.45), (Rgb(0xDCDDE8), 0.6), (Rgb(0xC3C5D6), 1)),
        Gradient(
            default,
            new(1, 0),
            (Colors.White, 0.12),
            (Rgb(0xC3C5D6), 0.12),
            (Rgb(0xDCDDE8), 0.48),
            (Rgb(0xECEDF4), 0.58),
            (Rgb(0xECEDF4), 0.7),
            (Colors.White, 0.9)));

    /// <summary>The colors of the blue color scheme, in which an arrow button has fills of its own.</summary>
    private static readonly ScrollPalette Blue = new(
        new(
            Gradient(default, new(1, 1), (Rgb(0xE1EAFE), 0), (Rgb(0xC3D3FD), 0.3), (Rgb(0xC3D3FD), 0.6), (Rgb(0xBBCDF9), 1)),
            Gradient(default, new(1, 1), (Rgb(0xFDFFFF), 0), (Rgb(0xE2F3FD), 0.25), (Rgb(0xB9DAFB), 1)),
            Gradient(default, new(1, 1), (Rgb(0x6E8EF1), 0), (Rgb(0x809DF1), 0.3), (Rgb(0xAFBFED), 0.7), (Rgb(0xD2DEEB), 1))),
        BlueThumbFill,
        Turn(BlueThumbFill, default, new(0, 1)),
        Same<Brush>(Solid(Rgb(0x4D6185))),
        new(Solid(Rgb(0xEEF4FE)), Solid(Rgb(0xFCFDFF)), Solid(Rgb(0xCFDDFD))),
        new(Solid(Rgb(0x8CB0F8)), Solid(Rgb(0x9CC5FF)), Solid(Rgb(0x839ED8))),
        new(CreatePen(Solid(Rgb(0xB4C8F6))), CreatePen(Solid(Rgb(0x98B1E4))), CreatePen(Solid(Rgb(0x838FDA)))),
        new(CreatePen(Solid(Rgb(0xB4C8F6))), CreatePen(Solid(Rgb(0xACCEFF))), CreatePen(Solid(Rgb(0x838FDA)))),
        Same(WhiteBorder),
        Same(WhiteBorder),
        ShadowPen(Color.FromArgb(0x00, 0xA0, 0xB5, 0xD3), Rgb(0xA0B5D3), Rgb(0x7C9FD3)),
        false);

    /// <summary>The colors of the olive color scheme.</summary>
    private static readonly ScrollPalette Olive = CreateOlive(
        Turn(OliveThumbFill, default, new(0, 1)),
        new(CreatePen(Solid(Rgb(0x8E997D))), CreatePen(Solid(Rgb(0xBDCB96))), CreatePen(Solid(Rgb(0x7A8B63)))));

    /// <summary>The colors of the silver color scheme, which changes its outer line with the state of the chrome and has no shadow.</summary>
    private static readonly ScrollPalette Silver = CreateSilver(
        Turn(SilverThumbFill, new(Half, 0), new(Half, 1)),
        CreatePen(Solid(Rgb(0x9495A2))),
        CreatePen(Solid(Rgb(0x5B6665))));

    /// <summary>Creates the colors of the olive color scheme.</summary>
    /// <param name="horizontalFill">The fills of a horizontal thumb, which an arrow button shares.</param>
    /// <param name="innerBorder">The inner lines of the frame, which a thumb and an arrow button share.</param>
    /// <returns>The colors.</returns>
    private static ScrollPalette CreateOlive(States<Brush> horizontalFill, States<Pen> innerBorder) => new(
        horizontalFill,
        OliveThumbFill,
        horizontalFill,
        Same<Brush>(Brushes.White),
        new(Solid(Rgb(0xD0DFAC)), Solid(Rgb(0xEBF5D4)), Solid(Rgb(0xB9D097))),
        new(Solid(Rgb(0x8C9D73)), Solid(Rgb(0xB6C68E)), Solid(Rgb(0x7A8B63))),
        innerBorder,
        innerBorder,
        Same(WhiteBorder),
        Same(WhiteBorder),
        ShadowPen(Color.FromArgb(0x00, 0xB6, 0xC1, 0xA6), Rgb(0x9BB181), Rgb(0x8B9377)),
        false);

    /// <summary>Creates the colors of the silver color scheme.</summary>
    /// <param name="horizontalFill">The fills of a horizontal thumb, which an arrow button shares.</param>
    /// <param name="outerBorder">The outer line of the frame at rest.</param>
    /// <param name="hoverOuterBorder">The outer line of the frame under the pointer, and of a pressed arrow button.</param>
    /// <returns>The colors.</returns>
    private static ScrollPalette CreateSilver(States<Brush> horizontalFill, Pen outerBorder, Pen hoverOuterBorder) => new(
        horizontalFill,
        SilverThumbFill,
        horizontalFill,
        new(Solid(Rgb(0x3F3D3D)), Solid(Rgb(0x202020)), Solid(Rgb(0x202020))),
        Same<Brush>(Brushes.White),
        Same<Brush>(Solid(Rgb(0x8E95A2))),
        Same(WhiteBorder),
        Same(WhiteBorder),
        new(outerBorder, hoverOuterBorder, hoverOuterBorder),
        new(outerBorder, hoverOuterBorder, CreatePen(Solid(Rgb(0x434848)))),
        null,
        true);

    /// <summary>Reads an opaque color from its red, green and blue bytes.</summary>
    /// <param name="value">The color, such as 0xC9D8FC.</param>
    /// <returns>The color.</returns>
    private static Color Rgb(int value) => Color.FromRgb((byte)(value >> RedShift), (byte)(value >> GreenShift), (byte)value);

    /// <summary>Uses one value for every state.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>The value at rest, under the pointer and while pressed.</returns>
    private static States<T> Same<T>(T value) => new(value, value, value);

    /// <summary>Creates a frozen solid brush.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The frozen brush.</returns>
    private static SolidColorBrush Solid(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>Creates a frozen pen of one unit.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>The frozen pen.</returns>
    private static Pen CreatePen(Brush brush)
    {
        var pen = new Pen { Brush = brush };
        pen.Freeze();
        return pen;
    }

    /// <summary>Creates a frozen gradient.</summary>
    /// <param name="start">The relative start point.</param>
    /// <param name="end">The relative end point.</param>
    /// <param name="stops">The colors and offsets of the gradient stops, in the order WPF adds them.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush Gradient(Point start, Point end, params ReadOnlySpan<(Color Color, double Offset)> stops)
    {
        var brush = new LinearGradientBrush { StartPoint = start, EndPoint = end };
        foreach (var (color, offset) in stops)
        {
            brush.GradientStops.Add(new(color, offset));
        }

        brush.Freeze();
        return brush;
    }

    /// <summary>Creates the pen of a shadow, which fades in from the upper edge to the middle.</summary>
    /// <param name="start">The transparent color at the upper edge.</param>
    /// <param name="middle">The color in the middle.</param>
    /// <param name="end">The color at the lower edge.</param>
    /// <returns>The frozen pen.</returns>
    private static Pen ShadowPen(Color start, Color middle, Color end) => CreatePen(Gradient(default, new(0, 1), (start, 0), (middle, Half), (end, 1)));

    /// <summary>Creates the fills of a horizontal thumb from those of a vertical one: the same colors in another direction.</summary>
    /// <param name="fills">The fills of the vertical thumb.</param>
    /// <param name="start">The relative start point.</param>
    /// <param name="end">The relative end point.</param>
    /// <returns>The fills.</returns>
    private static States<Brush> Turn(States<Brush> fills, Point start, Point end) =>
        new(Turn(fills.Rest, start, end), Turn(fills.Hover, start, end), Turn(fills.Pressed, start, end));

    /// <summary>Creates a gradient with the colors of another one in another direction.</summary>
    /// <param name="source">The gradient to take the colors from.</param>
    /// <param name="start">The relative start point.</param>
    /// <param name="end">The relative end point.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush Turn(Brush source, Point start, Point end)
    {
        var brush = new LinearGradientBrush { StartPoint = start, EndPoint = end };
        foreach (var stop in ((LinearGradientBrush)source).GradientStops)
        {
            brush.GradientStops.Add(new(stop.Color, stop.Offset));
        }

        brush.Freeze();
        return brush;
    }

    /// <summary>A value for each state of an enabled chrome.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="Rest">The value at rest.</param>
    /// <param name="Hover">The value under the pointer.</param>
    /// <param name="Pressed">The value while pressed.</param>
    private readonly record struct States<T>(T Rest, T Hover, T Pressed);

    /// <summary>The colors and the state a chrome is drawn in.</summary>
    /// <param name="Palette">The colors of the color scheme.</param>
    /// <param name="Enabled">Whether the chrome is enabled.</param>
    /// <param name="Hover">Whether the chrome is drawn as if the pointer were over it.</param>
    /// <param name="Pressed">Whether the chrome is drawn pressed.</param>
    private readonly record struct Look(ScrollPalette Palette, bool Enabled, bool Hover, bool Pressed)
    {
        /// <summary>Picks the value for the state of the chrome; pressed wins over the pointer.</summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="states">The values of an enabled chrome.</param>
        /// <param name="disabled">The value of a disabled chrome.</param>
        /// <returns>The value.</returns>
        internal T Pick<T>(States<T> states, T disabled)
        {
            if (!Enabled)
            {
                return disabled;
            }

            if (Pressed)
            {
                return states.Pressed;
            }

            return Hover ? states.Hover : states.Rest;
        }
    }

    /// <summary>The colors of a color scheme.</summary>
    /// <param name="ButtonFill">The fills of an arrow button and of a chrome without a glyph.</param>
    /// <param name="VerticalFill">The fills of a vertical thumb.</param>
    /// <param name="HorizontalFill">The fills of a horizontal thumb.</param>
    /// <param name="Arrow">The arrows.</param>
    /// <param name="Gripper">The lines of a gripper.</param>
    /// <param name="GripperShadow">The shadows of the lines of a gripper.</param>
    /// <param name="InnerBorder">The inner lines of the frame of an arrow button.</param>
    /// <param name="ThumbInnerBorder">The inner lines of the frame of a thumb.</param>
    /// <param name="OuterBorder">The outer lines of the frame of an arrow button.</param>
    /// <param name="ThumbOuterBorder">The outer lines of the frame of a thumb.</param>
    /// <param name="Shadow">The shadow below the frame; null for a color scheme without one.</param>
    /// <param name="AlwaysHasOuterLine">Whether the outer line is drawn even for a chrome without an outer border.</param>
    private sealed record ScrollPalette(
        States<Brush> ButtonFill,
        States<Brush> VerticalFill,
        States<Brush> HorizontalFill,
        States<Brush> Arrow,
        States<Brush> Gripper,
        States<Brush> GripperShadow,
        States<Pen> InnerBorder,
        States<Pen> ThumbInnerBorder,
        States<Pen> OuterBorder,
        States<Pen> ThumbOuterBorder,
        Pen Shadow,
        bool AlwaysHasOuterLine);
}
