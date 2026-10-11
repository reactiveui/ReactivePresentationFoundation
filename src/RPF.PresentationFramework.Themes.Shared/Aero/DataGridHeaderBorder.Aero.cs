// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/Microsoft/Windows/Themes/DataGridHeaderBorder.cs.
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Draws the Aero data grid header.</summary>
public sealed partial class DataGridHeaderBorder
{
    /// <summary>The index of the normal state in the state tables.</summary>
    private const int Normal = 0;

    /// <summary>The index of the hovered state in the state tables.</summary>
    private const int Hovered = 1;

    /// <summary>The index of the pressed state in the state tables.</summary>
    private const int Pressed = 2;

    /// <summary>The index of the sorted or selected state in the state tables.</summary>
    private const int Sorted = 3;

    /// <summary>The offset at which the glossy upper part of a header gradient ends.</summary>
    private const double GlossEnd = 0.4;

    /// <summary>The part of the header height the side lines stop short of.</summary>
    private const double SideGap = 0.95;

    /// <summary>The smallest size at which the pressed bevel is drawn.</summary>
    private const double MinimumBevelSize = 4;

    /// <summary>The thickness of the pressed top shadow and the smallest size with sides or a bottom line.</summary>
    private const double TwoPixels = 2;

    /// <summary>The smallest width at which the sort arrow is drawn.</summary>
    private const double MinimumArrowWidth = 14;

    /// <summary>The smallest height at which the sort arrow is drawn.</summary>
    private const double MinimumArrowHeight = 10;

    /// <summary>The width of the sort arrow.</summary>
    private const double ArrowWidth = 8;

    /// <summary>The height of the sort arrow and half of its width.</summary>
    private const double ArrowHeight = 4;

    /// <summary>The padding of a column header on the left and right.</summary>
    private const double ColumnPaddingHorizontal = 5;

    /// <summary>The padding of a column header on the top and bottom.</summary>
    private const double ColumnPaddingVertical = 4;

    /// <summary>The rotation that draws a row header with the column header code.</summary>
    private const double RowHeaderRotation = -90;

    /// <summary>The backgrounds by state.</summary>
    private static readonly Brush[] Backgrounds =
    [
        Gloss(Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0xF7, 0xF8, 0xFA), Color.FromRgb(0xF1, 0xF2, 0xF4)),
        Gloss(Color.FromRgb(0xE3, 0xF7, 0xFF), Color.FromRgb(0xE3, 0xF7, 0xFF), Color.FromRgb(0xBD, 0xED, 0xFF), Color.FromRgb(0xB7, 0xE7, 0xFB)),
        Gloss(Color.FromRgb(0xBC, 0xE4, 0xF9), Color.FromRgb(0xBC, 0xE4, 0xF9), Color.FromRgb(0x8D, 0xD6, 0xF7), Color.FromRgb(0x8A, 0xD1, 0xF5)),
        Gloss(Color.FromRgb(0xF2, 0xF9, 0xFC), Color.FromRgb(0xF2, 0xF9, 0xFC), Color.FromRgb(0xE1, 0xF1, 0xF9), Color.FromRgb(0xD8, 0xEC, 0xF6)),
    ];

    /// <summary>The separator brushes by state.</summary>
    private static readonly Brush[] Sides =
    [
        Gloss(Color.FromRgb(0xF2, 0xF2, 0xF2), Color.FromRgb(0xEF, 0xEF, 0xEF), Color.FromRgb(0xE7, 0xE8, 0xEA), Color.FromRgb(0xDE, 0xDF, 0xE1)),
        Gloss(Color.FromRgb(0x88, 0xCB, 0xEB), Color.FromRgb(0x88, 0xCB, 0xEB), Color.FromRgb(0x69, 0xBB, 0xE3), Color.FromRgb(0x69, 0xBB, 0xE3)),
        Gloss(Color.FromRgb(0x7A, 0x9E, 0xB1), Color.FromRgb(0x7A, 0x9E, 0xB1), Color.FromRgb(0x50, 0x91, 0xAF), Color.FromRgb(0x4D, 0x8D, 0xAD)),
        Solid(Color.FromRgb(0x96, 0xD9, 0xF9)),
    ];

    /// <summary>The bottom line brushes by state.</summary>
    private static readonly Brush[] Bottoms =
    [
        Solid(Color.FromRgb(0xD5, 0xD5, 0xD5)),
        Solid(Color.FromRgb(0x93, 0xC9, 0xE3)),
        Solid(Color.FromRgb(0x93, 0xC9, 0xE3)),
        Solid(Color.FromRgb(0x96, 0xD9, 0xF9)),
    ];

    /// <summary>The bevel drawn under the background of a header in the normal state.</summary>
    private static readonly Brush NormalBevel =
        Gloss(Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0xFC, 0xFC, 0xFD), Color.FromRgb(0xFB, 0xFC, 0xFC));

    /// <summary>The shadow along the top of a pressed header.</summary>
    private static readonly Brush PressedTop = Gradient(
        new(0, 1),
        (Color.FromRgb(0x86, 0xA3, 0xB2), 0),
        (Color.FromRgb(0x86, 0xA3, 0xB2), 0.1),
        (Color.FromRgb(0xAA, 0xCE, 0xE1), 0.9),
        (Color.FromRgb(0xAA, 0xCE, 0xE1), 1));

    /// <summary>The bevel just inside the sides of a pressed header.</summary>
    private static readonly Brush PressedBevel =
        Gloss(Color.FromRgb(0xA2, 0xCB, 0xE0), Color.FromRgb(0xA2, 0xCB, 0xE0), Color.FromRgb(0x72, 0xBC, 0xDF), Color.FromRgb(0x6E, 0xB8, 0xDC));

    /// <summary>The outline color of the sort arrow.</summary>
    private static readonly Brush ArrowBorder = Gradient(
        new(1, 1),
        (Color.FromRgb(0x3C, 0x5E, 0x72), 0),
        (Color.FromRgb(0x3C, 0x5E, 0x72), 0.1),
        (Color.FromRgb(0xC3, 0xE4, 0xF5), 1));

    /// <summary>The fill of the sort arrow.</summary>
    private static readonly Brush ArrowFill = Gradient(
        new(1, 1),
        (Color.FromRgb(0x61, 0x96, 0xB6), 0),
        (Color.FromRgb(0x61, 0x96, 0xB6), 0.1),
        (Color.FromRgb(0xCA, 0xE6, 0xF5), 1));

    /// <summary>The scale that shrinks the arrow fill inside its outline.</summary>
    private static readonly Transform ArrowFillScale = Frozen(new ScaleTransform(0.75, 0.75, 3.5, ArrowHeight));

    /// <summary>The arrow of an ascending sort.</summary>
    private static readonly Geometry ArrowUp = Triangle(new(0, ArrowHeight), new(ArrowHeight, 0), new(ArrowWidth, ArrowHeight));

    /// <summary>The arrow of a descending sort.</summary>
    private static readonly Geometry ArrowDown = Triangle(new(0, 0), new(ArrowWidth, 0), new(ArrowHeight, ArrowHeight));

    /// <summary>Gets the padding the Aero theme gives a column header.</summary>
    private Thickness? ThemeDefaultPadding =>
        Orientation == Orientation.Vertical ? new(ColumnPaddingHorizontal, ColumnPaddingVertical, ColumnPaddingHorizontal, ColumnPaddingVertical) : null;

    /// <summary>Freezes a freezable and returns it.</summary>
    /// <typeparam name="T">The freezable type.</typeparam>
    /// <param name="freezable">The object to freeze.</param>
    /// <returns>The frozen object.</returns>
    private static T Frozen<T>(T freezable)
        where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }

    /// <summary>Creates a frozen solid brush.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The frozen brush.</returns>
    private static SolidColorBrush Solid(Color color) => Frozen(new SolidColorBrush(color));

    /// <summary>Creates a frozen gradient from the top left corner to the given end point.</summary>
    /// <param name="end">The relative end point.</param>
    /// <param name="stops">The colors and offsets of the gradient stops.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush Gradient(Point end, params ReadOnlySpan<(Color Color, double Offset)> stops)
    {
        var brush = new LinearGradientBrush { StartPoint = default, EndPoint = end };
        foreach (var (color, offset) in stops)
        {
            brush.GradientStops.Add(new(color, offset));
        }

        return Frozen(brush);
    }

    /// <summary>Creates the frozen vertical gradient of a glossy header surface.</summary>
    /// <param name="top">The color at the top.</param>
    /// <param name="glossEnd">The color where the gloss ends.</param>
    /// <param name="bodyStart">The color where the body begins.</param>
    /// <param name="bottom">The color at the bottom.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush Gloss(Color top, Color glossEnd, Color bodyStart, Color bottom) =>
        Gradient(new(0, 1), (top, 0), (glossEnd, GlossEnd), (bodyStart, GlossEnd), (bottom, 1));

    /// <summary>Creates a frozen, filled triangle.</summary>
    /// <param name="first">The first corner.</param>
    /// <param name="second">The second corner.</param>
    /// <param name="third">The third corner.</param>
    /// <returns>The frozen geometry.</returns>
    private static PathGeometry Triangle(Point first, Point second, Point third)
    {
        var figure = new PathFigure { StartPoint = first, IsClosed = true };
        figure.Segments.Add(new LineSegment(second, false));
        figure.Segments.Add(new LineSegment(third, false));
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return Frozen(geometry);
    }

    /// <summary>Draws the pressed top shadow and the bevels inside the sides.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="size">The size of the header in column header orientation.</param>
    private static void DrawPressedBevel(DrawingContext dc, Size size)
    {
        if (size.Width < MinimumBevelSize || size.Height < MinimumBevelSize)
        {
            return;
        }

        dc.DrawRectangle(PressedTop, null, new(0, 0, size.Width, TwoPixels));
        dc.DrawRectangle(PressedBevel, null, new(1, 0, 1, size.Height - SideGap));
        dc.DrawRectangle(PressedBevel, null, new(size.Width - TwoPixels, 0, 1, size.Height - SideGap));
    }

    /// <summary>Draws the sort arrow centered at the top of the header.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="size">The size of the header in column header orientation.</param>
    /// <param name="ascending">Whether the sort is ascending.</param>
    private static void DrawSortArrow(DrawingContext dc, Size size, bool ascending)
    {
        if (size.Width <= MinimumArrowWidth || size.Height <= MinimumArrowHeight)
        {
            return;
        }

        var arrow = ascending ? ArrowUp : ArrowDown;
        dc.PushTransform(Frozen(new TranslateTransform((size.Width - ArrowWidth) / TwoPixels, 1)));
        dc.DrawGeometry(ArrowBorder, null, arrow);
        dc.PushTransform(ArrowFillScale);
        dc.DrawGeometry(ArrowFill, null, arrow);
        dc.Pop();
        dc.Pop();
    }

    /// <summary>Draws the header in the Aero style.</summary>
    /// <param name="dc">The drawing context.</param>
    private void RenderTheme(DrawingContext dc)
    {
        var size = RenderSize;
        var horizontal = Orientation == Orientation.Horizontal;
        var clickable = IsClickable && IsEnabled;
        var sortDirection = SortDirection;
        var state = GetState(clickable, sortDirection is not null);
        if (horizontal)
        {
            // A row header is the column header rotated a quarter turn.
            var rotate = default(Matrix);
            rotate.RotateAt(RowHeaderRotation, 0, 0);
            var move = default(Matrix);
            move.Translate(0, size.Height);
            dc.PushTransform(Frozen(new MatrixTransform(rotate * move)));
            size = new(size.Height, size.Width);
        }

        var area = new Rect(0, 0, size.Width, size.Height);
        if (state == Normal)
        {
            dc.DrawRectangle(NormalBevel, null, area);
        }

        dc.DrawRectangle(Backgrounds[state], null, area);
        DrawSides(dc, size, state);

        if (state == Pressed)
        {
            DrawPressedBevel(dc, size);
        }

        if (size.Height >= TwoPixels)
        {
            dc.DrawRectangle(Bottoms[state], null, new(0, size.Height - 1, size.Width, 1));
        }

        if (sortDirection is { } direction)
        {
            DrawSortArrow(dc, size, direction == ListSortDirection.Ascending);
        }

        if (!horizontal)
        {
            return;
        }

        dc.Pop();
    }

    /// <summary>Draws the separators along the left and right edges.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="size">The size of the header in column header orientation.</param>
    /// <param name="state">The index of the visual state.</param>
    private void DrawSides(DrawingContext dc, Size size, int state)
    {
        if (size.Width < TwoPixels || SeparatorVisibility != Visibility.Visible)
        {
            return;
        }

        var side = SeparatorBrush ?? Sides[state];
        var sideHeight = Math.Max(0, size.Height - SideGap);
        dc.DrawRectangle(side, null, new(0, 0, 1, sideHeight));
        dc.DrawRectangle(side, null, new(size.Width - 1, 0, 1, sideHeight));
    }

    /// <summary>Gets the index of the visual state in the state tables.</summary>
    /// <param name="clickable">Whether the header responds to the pointer.</param>
    /// <param name="sorted">Whether the column is sorted.</param>
    /// <returns>The state index.</returns>
    private int GetState(bool clickable, bool sorted)
    {
        if (clickable && IsPressed)
        {
            return Pressed;
        }

        if (clickable && IsHovered)
        {
            return Hovered;
        }

        return sorted || IsSelected ? Sorted : Normal;
    }
}
