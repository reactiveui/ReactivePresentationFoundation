// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.AeroLite/Microsoft/Windows/Themes/DataGridHeaderBorder.cs.
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Draws the AeroLite data grid header: a flat fill, one pixel separators and a black sort arrow.</summary>
public sealed partial class DataGridHeaderBorder
{
    /// <summary>The index of the look of a header at rest.</summary>
    private const int Normal = 0;

    /// <summary>The index of the look of a header under the pointer.</summary>
    private const int Hovered = 1;

    /// <summary>The index of the look of a pressed header.</summary>
    private const int Pressed = 2;

    /// <summary>The smallest size in which separators are drawn.</summary>
    private const double TwoPixels = 2;

    /// <summary>The width a header must exceed to show a sort arrow.</summary>
    private const double MinimumArrowWidth = 14;

    /// <summary>The height a header must exceed to show a sort arrow.</summary>
    private const double MinimumArrowHeight = 10;

    /// <summary>The width of the sort arrow.</summary>
    private const double ArrowWidth = 8;

    /// <summary>The height of the sort arrow, which is also the middle of its width.</summary>
    private const double ArrowHeight = 4;

    /// <summary>The horizontal padding of a column header.</summary>
    private const double ColumnPaddingHorizontal = 5;

    /// <summary>The vertical padding of a column header.</summary>
    private const double ColumnPaddingVertical = 4;

    /// <summary>The rotation that turns a column header into a row header.</summary>
    private const double RowHeaderRotation = -90;

    /// <summary>The fills of the looks.</summary>
    private static readonly Brush[] Backgrounds =
    [
        Solid(Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF)),
        Solid(Color.FromArgb(0xFF, 0xBC, 0xEC, 0xFC)),
        Solid(Color.FromArgb(0xFF, 0x85, 0xD2, 0xF5)),
    ];

    /// <summary>The separators of the looks.</summary>
    private static readonly Brush[] Sides =
    [
        Solid(Color.FromArgb(0xFF, 0xDE, 0xDF, 0xE1)),
        Solid(Color.FromArgb(0xFF, 0x69, 0xBB, 0xE3)),
        Solid(Color.FromArgb(0xFF, 0x4F, 0x90, 0xAE)),
    ];

    /// <summary>The fill of the sort arrow.</summary>
    private static readonly Brush ArrowFill = Solid(Color.FromArgb(0xFF, 0x00, 0x00, 0x00));

    /// <summary>The arrow of an ascending sort.</summary>
    private static readonly Geometry ArrowUp = Triangle(new(0, ArrowHeight), new(ArrowHeight, 0), new(ArrowWidth, ArrowHeight));

    /// <summary>The arrow of a descending sort.</summary>
    private static readonly Geometry ArrowDown = Triangle(new(0, 0), new(ArrowWidth, 0), new(ArrowHeight, ArrowHeight));

    /// <summary>Gets the padding the AeroLite theme gives a column header.</summary>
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

        dc.PushTransform(Frozen(new TranslateTransform((size.Width - ArrowWidth) / TwoPixels, 1)));
        dc.DrawGeometry(ArrowFill, null, ascending ? ArrowUp : ArrowDown);
        dc.Pop();
    }

    /// <summary>Draws the header in the AeroLite style.</summary>
    /// <param name="dc">The drawing context.</param>
    private void RenderTheme(DrawingContext dc)
    {
        var size = RenderSize;
        var horizontal = Orientation == Orientation.Horizontal;
        var state = GetState();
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

        dc.DrawRectangle(Backgrounds[state], null, new(0, 0, size.Width, size.Height));
        if (SeparatorVisibility == Visibility.Visible)
        {
            DrawSeparators(dc, size, state, horizontal);
        }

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

    /// <summary>Draws the separators around the header.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="size">The size of the header in column header orientation.</param>
    /// <param name="state">The index of the look.</param>
    /// <param name="horizontal">Whether the header is a row header.</param>
    private void DrawSeparators(DrawingContext dc, Size size, int state, bool horizontal)
    {
        var side = SeparatorBrush ?? Sides[state];
        if (size.Width >= TwoPixels)
        {
            // A header at rest shares a separator with its neighbor: a row header keeps its first one, a column header its last one.
            // As in WPF the second separator of a row header lies just past its edge, and the first one of a column header just before it.
            if (horizontal || state != Normal)
            {
                dc.DrawRectangle(side, null, new(horizontal ? 0 : -1, 0, 1, size.Height));
            }

            if (!horizontal || state != Normal)
            {
                dc.DrawRectangle(side, null, new(horizontal ? size.Width : size.Width - 1, 0, 1, size.Height));
            }
        }

        if (size.Height < TwoPixels)
        {
            return;
        }

        dc.DrawRectangle(side, null, new(0, 0, size.Width, 1));
        dc.DrawRectangle(side, null, new(0, size.Height - 1, size.Width, 1));
    }

    /// <summary>Gets the index of the look of the header: only a header that can be clicked and is enabled shows the pointer.</summary>
    /// <returns>The index.</returns>
    private int GetState()
    {
        if (!IsClickable || !IsEnabled)
        {
            return Normal;
        }

        if (IsPressed)
        {
            return Pressed;
        }

        return IsHovered ? Hovered : Normal;
    }
}
