// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Classic/Microsoft/Windows/Themes/DataGridHeaderBorder.cs.
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Draws the Classic data grid header: a raised button face in the system colors, sunken while pressed, with a sort arrow at its far end.</summary>
public sealed partial class DataGridHeaderBorder
{
    /// <summary>The size a header must exceed to show its edges.</summary>
    private const double MinimumEdgeSize = 3;

    /// <summary>The space the two lines of an edge take.</summary>
    private const double TwoLines = 2;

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

    /// <summary>Identifies the property that follows the system color of a control face, so that the header is drawn again when the color changes.</summary>
    private static readonly DependencyProperty ControlBrushProperty = DependencyProperty.Register(
        "ControlBrush",
        typeof(Brush),
        typeof(DataGridHeaderBorder),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>The arrow of an ascending sort.</summary>
    private static readonly Geometry ArrowUp = Triangle(new(0, ArrowHeight), new(ArrowHeight, 0), new(ArrowWidth, ArrowHeight));

    /// <summary>The arrow of a descending sort.</summary>
    private static readonly Geometry ArrowDown = Triangle(new(0, 0), new(ArrowWidth, 0), new(ArrowHeight, ArrowHeight));

    /// <summary>Gets the padding of the theme: the Classic theme has none of its own.</summary>
    private static Thickness? ThemeDefaultPadding => null;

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
        geometry.Freeze();
        return geometry;
    }

    /// <summary>Draws the sunken edges of a pressed header.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="size">The size of the header.</param>
    private static void DrawPressedEdges(DrawingContext dc, Size size)
    {
        var dark = SystemColors.ControlDarkBrush;
        dc.DrawRectangle(dark, null, new(0, 0, size.Width, 1));
        dc.DrawRectangle(dark, null, new(0, 0, 1, size.Height));
        dc.DrawRectangle(dark, null, new(0, Math.Max(0, size.Height - 1), size.Width, 1));
        dc.DrawRectangle(dark, null, new(Math.Max(0, size.Width - 1), 0, 1, size.Height));
    }

    /// <summary>Draws the sort arrow at the far end of the header, in the middle of its height.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="size">The size of the header.</param>
    /// <param name="ascending">Whether the sort is ascending.</param>
    private static void DrawSortArrow(DrawingContext dc, Size size, bool ascending)
    {
        if (size.Width <= MinimumArrowWidth || size.Height <= MinimumArrowHeight)
        {
            return;
        }

        var position = new TranslateTransform(size.Width - ArrowInset, (size.Height - ArrowHeight) / TwoLines);
        position.Freeze();
        dc.PushTransform(position);
        dc.DrawGeometry(SystemParameters.HighContrast ? SystemColors.ControlTextBrush : SystemColors.GrayTextBrush, null, ascending ? ArrowUp : ArrowDown);
        dc.Pop();
    }

    /// <summary>Draws the header in the Classic style.</summary>
    /// <param name="dc">The drawing context.</param>
    private void RenderTheme(DrawingContext dc)
    {
        var size = RenderSize;
        dc.DrawRectangle(EnsureControlBrush(), null, new(0, 0, size.Width, size.Height));
        if (size.Width > MinimumEdgeSize && size.Height > MinimumEdgeSize)
        {
            if (IsClickable && IsEnabled && IsPressed)
            {
                DrawPressedEdges(dc, size);
            }
            else
            {
                DrawRaisedEdges(dc, size);
            }
        }

        if (SortDirection is not { } direction)
        {
            return;
        }

        DrawSortArrow(dc, size, direction == ListSortDirection.Ascending);
    }

    /// <summary>
    /// Draws the raised edges of a header at rest: light at the near edges and dark at the far ones. The edge towards the next header is
    /// drawn only with a separator brush, which then replaces the dark lines of both far edges.
    /// </summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="size">The size of the header.</param>
    private void DrawRaisedEdges(DrawingContext dc, Size size)
    {
        var horizontal = Orientation == Orientation.Horizontal;
        var separator = SeparatorVisibility == Visibility.Visible ? SeparatorBrush : null;
        var right = horizontal ? SystemColors.ControlDarkDarkBrush : separator;
        var bottom = horizontal ? separator : SystemColors.ControlDarkDarkBrush;
        var light = SystemColors.ControlLightBrush;
        dc.DrawRectangle(light, null, new(0, 0, 1, Math.Max(0, size.Height - 1)));
        dc.DrawRectangle(light, null, new(0, 0, Math.Max(0, size.Width - 1), 1));
        if (right is not null)
        {
            if (separator is null)
            {
                dc.DrawRectangle(SystemColors.ControlDarkBrush, null, new(Math.Max(0, size.Width - TwoLines), 1, 1, Math.Max(0, size.Height - TwoLines)));
            }

            dc.DrawRectangle(right, null, new(Math.Max(0, size.Width - 1), 0, 1, size.Height));
        }

        if (bottom is null)
        {
            return;
        }

        if (separator is null)
        {
            dc.DrawRectangle(SystemColors.ControlDarkBrush, null, new(1, Math.Max(0, size.Height - TwoLines), Math.Max(0, size.Width - TwoLines), 1));
        }

        dc.DrawRectangle(bottom, null, new(0, Math.Max(0, size.Height - 1), size.Width, 1));
    }

    /// <summary>Gets the brush of a control face, after making the header follow the system color.</summary>
    /// <returns>The brush.</returns>
    private Brush EnsureControlBrush()
    {
        if (ReadLocalValue(ControlBrushProperty) == DependencyProperty.UnsetValue)
        {
            SetResourceReference(ControlBrushProperty, SystemColors.ControlBrushKey);
        }

        return (Brush)GetValue(ControlBrushProperty);
    }
}
