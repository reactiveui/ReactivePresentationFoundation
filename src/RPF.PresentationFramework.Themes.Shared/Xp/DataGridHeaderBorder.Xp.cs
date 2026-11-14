// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Luna/Microsoft/Windows/Themes/DataGridHeaderBorder.cs
// and src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Royale/Microsoft/Windows/Themes/DataGridHeaderBorder.cs.
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>
/// Draws the data grid header of the Luna and Royale themes, which differ in their colors only: a soft gradient with a gripper towards
/// the next header, an orange tab along the far edge under the pointer, a sunken look while pressed, and a sort arrow at the far end.
/// </summary>
public sealed partial class DataGridHeaderBorder
{
    /// <summary>The offset at which the fill of a header at rest starts to darken.</summary>
    private const double BodyEnd = 0.85;

    /// <summary>The offset at which the shadow at the top of a pressed header ends.</summary>
    private const double PressedShadowEnd = 0.1;

    /// <summary>The offset at which the first color of a gripper ends.</summary>
    private const double GripperNear = 0.25;

    /// <summary>The offset at which the second color of a gripper starts.</summary>
    private const double GripperFar = 0.75;

    /// <summary>The offset at which the tab reaches its body color, counted from either end.</summary>
    private const double TabEdge = 0.1;

    /// <summary>The smallest width in which the tab under the pointer is drawn.</summary>
    private const double MinimumTabWidth = 6;

    /// <summary>The smallest height in which the tab is drawn, and the smallest width in which the gripper is drawn; also the inset of the gripper.</summary>
    private const double FourUnits = 4;

    /// <summary>The height of the tab.</summary>
    private const double TabHeight = 3;

    /// <summary>The middle of the outline of the tab, half a unit inside its edge.</summary>
    private const double HalfLine = 0.5;

    /// <summary>The inner corner of the tab, and the turn of its corner arcs relative to its lower edge.</summary>
    private const double TabCorner = 2.5;

    /// <summary>The radius of the corners of the tab; also the width of the gripper and the smallest size of a pressed border.</summary>
    private const double TwoUnits = 2;

    /// <summary>The rotation of the corner arcs of the tab, which has no effect on a circular arc.</summary>
    private const double ArcRotation = 90;

    /// <summary>The space the gripper leaves above and below itself together.</summary>
    private const double GripperInsetBoth = 8;

    /// <summary>The width a header must exceed to show a sort arrow.</summary>
    private const double MinimumArrowWidth = 14;

    /// <summary>The height a header must exceed to show a sort arrow.</summary>
    private const double MinimumArrowHeight = 10;

    /// <summary>The distance of the sort arrow from the far end of the header.</summary>
    private const double ArrowInset = 15;

    /// <summary>The width of the sort arrow.</summary>
    private const double ArrowWidth = 10;

    /// <summary>The height of the sort arrow, which is also the middle of its width.</summary>
    private const double ArrowHeight = 5;

    /// <summary>The rotation that turns a column header into a row header.</summary>
    private const double RowHeaderRotation = -90;

    /// <summary>The colors of the silver color scheme of Luna, which are also the colors of Royale.</summary>
    private static readonly HeaderPalette Silver = new(
        Fill(Color.FromArgb(0xFF, 0xF9, 0xFA, 0xFD), Color.FromArgb(0xFF, 0xBD, 0xBE, 0xCE)),
        Fill(Color.FromArgb(0xFF, 0xFE, 0xFE, 0xFE), Color.FromArgb(0xFF, 0xBD, 0xBE, 0xCE)),
        PressedFill(Color.FromArgb(0xFF, 0xB9, 0xB9, 0xC8), Color.FromArgb(0xFF, 0xEC, 0xEC, 0xF3)),
        Solid(Color.FromArgb(0xFF, 0x80, 0x80, 0x99)),
        CreateOrangeTabStroke(),
        CreateOrangeTabFill());

    /// <summary>The gripper of a row header: lit first, then in shadow.</summary>
    private static readonly Brush HorizontalGripper = Gripper(Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF), Color.FromArgb(0xFF, 0xC7, 0xC5, 0xB2));

    /// <summary>The gripper of a column header: in shadow first, then lit.</summary>
    private static readonly Brush VerticalGripper = Gripper(Color.FromArgb(0xFF, 0xC7, 0xC5, 0xB2), Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF));

    /// <summary>The fill of the sort arrow.</summary>
    private static readonly Brush ArrowFill = Solid(Color.FromArgb(0xFF, 0xAC, 0xA8, 0x99));

    /// <summary>The arrow of an ascending sort.</summary>
    private static readonly Geometry ArrowUp = Triangle(new(0, ArrowHeight), new(ArrowHeight, 0), new(ArrowWidth, ArrowHeight));

    /// <summary>The arrow of a descending sort.</summary>
    private static readonly Geometry ArrowDown = Triangle(new(0, 0), new(ArrowWidth, 0), new(ArrowHeight, ArrowHeight));

    /// <summary>Gets the padding of the theme: these themes have none of their own.</summary>
    private static Thickness? ThemeDefaultPadding => null;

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

    /// <summary>Creates a frozen pen of one unit.</summary>
    /// <param name="color">The color.</param>
    /// <returns>The frozen pen.</returns>
    private static Pen CreatePen(Color color) => Frozen(new Pen(Solid(color), 1));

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

    /// <summary>Creates the outline of the orange tab, which every color scheme but the olive one uses.</summary>
    /// <returns>The frozen pen.</returns>
    private static Pen CreateOrangeTabStroke() => CreatePen(Color.FromArgb(0xFF, 0xF8, 0xA9, 0x00));

    /// <summary>Creates the fill of the orange tab, which every color scheme but the olive one uses.</summary>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush CreateOrangeTabFill() => Gradient(
        new(1, 0),
        (Color.FromArgb(0xFF, 0xFC, 0xE0, 0xA6), 0),
        (Color.FromArgb(0xFF, 0xF6, 0xC4, 0x56), TabEdge),
        (Color.FromArgb(0xFF, 0xF6, 0xC4, 0x56), 1 - TabEdge),
        (Color.FromArgb(0xFF, 0xDF, 0x97, 0x00), 1));

    /// <summary>Creates the fill of a header that is not pressed: one color that darkens towards the lower edge.</summary>
    /// <param name="body">The color of the body.</param>
    /// <param name="edge">The color at the lower edge.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush Fill(Color body, Color edge) => Gradient(new(0, 1), (body, 0), (body, BodyEnd), (edge, 1));

    /// <summary>Creates the fill of a pressed header: a shadow at the top over one color.</summary>
    /// <param name="shadow">The color of the shadow.</param>
    /// <param name="body">The color of the body.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush PressedFill(Color shadow, Color body) => Gradient(new(0, 1), (shadow, 0), (body, PressedShadowEnd), (body, 1));

    /// <summary>Creates a gripper: two lines of one unit next to each other.</summary>
    /// <param name="near">The color of the near line.</param>
    /// <param name="far">The color of the far line.</param>
    /// <returns>The frozen brush.</returns>
    private static LinearGradientBrush Gripper(Color near, Color far) => Gradient(new(1, 0), (near, 0), (near, GripperNear), (far, GripperFar), (far, 1));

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

    /// <summary>Creates the outline of the tab under the pointer: a bar whose lower corners are rounded.</summary>
    /// <param name="width">The width of the header.</param>
    /// <returns>The frozen geometry.</returns>
    private static PathGeometry CreateTab(double width)
    {
        var corner = new Size(TwoUnits, TwoUnits);
        var figure = new PathFigure { StartPoint = new(HalfLine, HalfLine), IsClosed = true };
        figure.Segments.Add(new LineSegment(new(width - HalfLine, HalfLine), true));
        figure.Segments.Add(new ArcSegment(new(width - TabCorner, TabCorner), corner, ArcRotation, false, SweepDirection.Clockwise, true));
        figure.Segments.Add(new LineSegment(new(TabCorner, TabCorner), true));
        figure.Segments.Add(new ArcSegment(new(HalfLine, HalfLine), corner, ArcRotation, false, SweepDirection.Clockwise, true));
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return Frozen(geometry);
    }

    /// <summary>Draws the sort arrow at the far end of the header, in the middle of its height.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="size">The size of the header in column header orientation.</param>
    /// <param name="ascending">Whether the sort is ascending.</param>
    private static void DrawSortArrow(DrawingContext dc, Size size, bool ascending)
    {
        if (size.Width <= MinimumArrowWidth || size.Height <= MinimumArrowHeight)
        {
            return;
        }

        dc.PushTransform(Frozen(new TranslateTransform(size.Width - ArrowInset, (size.Height - ArrowHeight) / TwoUnits)));
        dc.DrawGeometry(ArrowFill, null, ascending ? ArrowUp : ArrowDown);
        dc.Pop();
    }

    /// <summary>Draws the tab along the far edge of a header under the pointer.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="size">The size of the header in column header orientation.</param>
    /// <param name="palette">The colors of the theme.</param>
    private static void DrawTab(DrawingContext dc, Size size, HeaderPalette palette)
    {
        if (size.Width < MinimumTabWidth || size.Height < FourUnits)
        {
            return;
        }

        dc.PushTransform(Frozen(new TranslateTransform(0, size.Height - TabHeight)));
        dc.DrawGeometry(palette.TabFill, palette.TabStroke, CreateTab(size.Width));
        dc.Pop();
    }

    /// <summary>Draws a pressed header: its fill and its sunken near and lower edges.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="size">The size of the header in column header orientation.</param>
    /// <param name="palette">The colors of the theme.</param>
    private static void DrawPressed(DrawingContext dc, Size size, HeaderPalette palette)
    {
        dc.DrawRectangle(palette.Pressed, null, new(0, 0, size.Width, size.Height));
        if (size.Width < TwoUnits || size.Height < TwoUnits)
        {
            return;
        }

        dc.DrawRectangle(palette.PressedBorder, null, new(0, 0, 1, size.Height));
        dc.DrawRectangle(palette.PressedBorder, null, new(0, Math.Max(0, size.Height - 1), size.Width, 1));
    }

    /// <summary>Draws the header in the style of the theme.</summary>
    /// <param name="dc">The drawing context.</param>
    private void RenderTheme(DrawingContext dc)
    {
        var size = RenderSize;
        var horizontal = Orientation == Orientation.Horizontal;
        var clickable = IsClickable && IsEnabled;
        var pressed = clickable && IsPressed;
        var hovered = clickable && IsHovered;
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

        DrawState(dc, size, Palette, pressed, hovered, horizontal);
        if (SortDirection is { } direction)
        {
            DrawSortArrow(dc, size, direction == ListSortDirection.Ascending);
        }

        if (!horizontal)
        {
            return;
        }

        dc.Pop();
    }

    /// <summary>Draws the fill of the header and what its state adds: the tab under the pointer, the sunken edges, or the gripper.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="size">The size of the header in column header orientation.</param>
    /// <param name="palette">The colors of the theme.</param>
    /// <param name="pressed">Whether the header is pressed.</param>
    /// <param name="hovered">Whether the pointer is over the header.</param>
    /// <param name="horizontal">Whether the header is a row header.</param>
    private void DrawState(DrawingContext dc, Size size, HeaderPalette palette, bool pressed, bool hovered, bool horizontal)
    {
        if (pressed)
        {
            DrawPressed(dc, size, palette);
            return;
        }

        // A selected header has the lighter fill of a header under the pointer, without its tab.
        dc.DrawRectangle(hovered || IsSelected ? palette.Hover : palette.Rest, null, new(0, 0, size.Width, size.Height));
        if (hovered)
        {
            DrawTab(dc, size, palette);
            return;
        }

        if (size.Width < FourUnits || SeparatorVisibility != Visibility.Visible)
        {
            return;
        }

        var gripper = SeparatorBrush ?? (horizontal ? HorizontalGripper : VerticalGripper);
        dc.DrawRectangle(gripper, null, new(horizontal ? 0 : Math.Max(0, size.Width - TwoUnits), FourUnits, TwoUnits, Math.Max(0, size.Height - GripperInsetBoth)));
    }

    /// <summary>The colors of one color scheme.</summary>
    /// <param name="Rest">The fill of a header at rest.</param>
    /// <param name="Hover">The fill of a header under the pointer and of a selected header.</param>
    /// <param name="Pressed">The fill of a pressed header.</param>
    /// <param name="PressedBorder">The sunken edges of a pressed header.</param>
    /// <param name="TabStroke">The outline of the tab under the pointer.</param>
    /// <param name="TabFill">The fill of the tab under the pointer.</param>
    private sealed record HeaderPalette(Brush Rest, Brush Hover, Brush Pressed, Brush PressedBorder, Pen TabStroke, Brush TabFill);
}
