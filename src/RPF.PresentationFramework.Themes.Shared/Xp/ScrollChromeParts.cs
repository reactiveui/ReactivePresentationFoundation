// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Luna/Microsoft/Windows/Themes/ScrollChrome.cs.
using System.Windows;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

/// <summary>The parts the Luna and the Royale scroll chrome have in common: where the frame goes, the arrows and the lines of a gripper.</summary>
internal static class ScrollChromeParts
{
    /// <summary>Half, which places a line of one unit on its pixel and centers a glyph.</summary>
    private const double Half = 0.5;

    /// <summary>The distance between two gripper lines; also what the thumb must exceed across its bar to show a gripper.</summary>
    private const double TwoUnits = 2;

    /// <summary>The length a thumb must exceed along its bar to show a gripper; also the span of the gripper lines.</summary>
    private const double GripperSpan = 8;

    /// <summary>The largest length of a gripper line, with its shadow.</summary>
    private const double GripperLength = 6;

    /// <summary>The distance from the middle of the thumb to the first gripper line.</summary>
    private const double GripperStart = 4;

    /// <summary>The longer side of an arrow.</summary>
    private const double ArrowLong = 9;

    /// <summary>The shorter side of an arrow, along the direction it points in.</summary>
    private const double ArrowShort = 8;

    /// <summary>The arrow that points left.</summary>
    private static readonly Geometry LeftArrow = CreateArrow(new(4.5, 0), new(0, 4.5), new(4.5, 9), new(6, 7.5), new(3, 4.5), new(6, 1.5));

    /// <summary>The arrow that points right.</summary>
    private static readonly Geometry RightArrow = CreateArrow(new(3.5, 0), new(8, 4.5), new(3.5, 9), new(2, 7.5), new(5, 4.5), new(2, 1.5));

    /// <summary>The arrow that points up.</summary>
    private static readonly Geometry UpArrow = CreateArrow(new(0, 4.5), new(4.5, 0), new(9, 4.5), new(7.5, 6), new(4.5, 3), new(1.5, 6));

    /// <summary>The arrow that points down.</summary>
    private static readonly Geometry DownArrow = CreateArrow(new(0, 3.5), new(4.5, 8), new(9, 3.5), new(7.5, 2), new(4.5, 5), new(1.5, 2));

    /// <summary>Determines whether a value is a glyph the theme knows.</summary>
    /// <param name="o">The value.</param>
    /// <returns>Whether the value can be set.</returns>
    internal static bool IsValidScrollGlyph(object? o) => o is ScrollGlyph and >= ScrollGlyph.None and <= ScrollGlyph.HorizontalGripper;

    /// <summary>Determines whether a glyph is a gripper.</summary>
    /// <param name="glyph">The glyph.</param>
    /// <returns>Whether the chrome is a thumb.</returns>
    internal static bool IsGripper(ScrollGlyph glyph) => glyph is ScrollGlyph.HorizontalGripper or ScrollGlyph.VerticalGripper;

    /// <summary>Gets the bounds of a chrome inside its padding. Padding that nothing set is not applied; padding that does not fit leaves no room.</summary>
    /// <param name="chrome">The chrome.</param>
    /// <param name="paddingProperty">The padding property of the chrome.</param>
    /// <returns>The bounds.</returns>
    internal static Rect PaddedBounds(FrameworkElement chrome, DependencyProperty paddingProperty)
    {
        var (width, height) = (chrome.ActualWidth, chrome.ActualHeight);
        var source = DependencyPropertyHelper.GetValueSource(chrome, paddingProperty);
        if (source is { BaseValueSource: BaseValueSource.Default, IsExpression: false, IsAnimated: false, IsCoerced: false, IsCurrent: false })
        {
            return new(0, 0, width, height);
        }

        var padding = (Thickness)chrome.GetValue(paddingProperty)!;
        var horizontal = padding.Left + padding.Right;
        var vertical = padding.Top + padding.Bottom;
        return new(
            horizontal >= width ? 0 : padding.Left,
            vertical >= height ? 0 : padding.Top,
            horizontal >= width ? 0 : width - horizontal,
            vertical >= height ? 0 : height - vertical);
    }

    /// <summary>Places the frame on whole pixels and leaves a gap of one unit towards the content next to the bar.</summary>
    /// <param name="bounds">The bounds inside the padding.</param>
    /// <param name="glyph">The glyph, which tells the direction of the bar.</param>
    /// <returns>The bounds of the middle of the outer line of the frame.</returns>
    internal static Rect AlignToBar(Rect bounds, ScrollGlyph glyph)
    {
        var (x, y, width, height) = (bounds.X, bounds.Y, bounds.Width, bounds.Height);
        if (width >= 1 && height >= 1)
        {
            (x, y, width, height) = (x + Half, y + Half, width - 1, height - 1);
        }

        if (glyph is ScrollGlyph.LeftArrow or ScrollGlyph.RightArrow or ScrollGlyph.HorizontalGripper)
        {
            return height >= 1 ? new(x, y + 1, width, height - 1) : new(x, y, width, height);
        }

        return glyph != ScrollGlyph.None && width >= 1 ? new(x + 1, y, width - 1, height) : new(x, y, width, height);
    }

    /// <summary>Draws the four lines of a gripper across the middle of a thumb that is long enough for them, each with a shadow one unit down and across.</summary>
    /// <param name="dc">The drawing context.</param>
    /// <param name="bounds">The bounds inside the frame.</param>
    /// <param name="horizontal">Whether the thumb belongs to a horizontal bar.</param>
    /// <param name="glyph">The brush of the lines.</param>
    /// <param name="shadow">The brush of the shadows of the lines.</param>
    internal static void DrawGripper(DrawingContext dc, Rect bounds, bool horizontal, Brush glyph, Brush shadow)
    {
        var along = horizontal ? bounds.Width : bounds.Height;
        var across = horizontal ? bounds.Height : bounds.Width;
        if (along <= GripperSpan || across <= TwoUnits)
        {
            return;
        }

        var length = Math.Min(GripperLength, across);
        var alongStart = (horizontal ? bounds.X : bounds.Y) + ((along * Half) - GripperStart);
        var acrossStart = (horizontal ? bounds.Y : bounds.X) + ((across - length) * Half);
        length--;
        for (var offset = 0; offset < GripperSpan; offset += (int)TwoUnits)
        {
            var line = alongStart + offset;
            dc.DrawRectangle(glyph, null, horizontal ? new(line, acrossStart, 1, length) : new(acrossStart, line, length, 1));
            dc.DrawRectangle(shadow, null, horizontal ? new(line + 1, acrossStart + 1, 1, length) : new(acrossStart + 1, line + 1, length, 1));
        }
    }

    /// <summary>Selects the geometry of an arrow.</summary>
    /// <param name="glyph">The arrow.</param>
    /// <returns>The geometry.</returns>
    internal static Geometry SelectArrow(ScrollGlyph glyph)
    {
        if (glyph == ScrollGlyph.LeftArrow)
        {
            return LeftArrow;
        }

        if (glyph == ScrollGlyph.RightArrow)
        {
            return RightArrow;
        }

        return glyph == ScrollGlyph.UpArrow ? UpArrow : DownArrow;
    }

    /// <summary>Creates the transform that centers an arrow in the bounds, shrinking it when the bounds are smaller than the arrow.</summary>
    /// <param name="bounds">The bounds inside the frame.</param>
    /// <param name="glyph">The arrow.</param>
    /// <returns>The transform, or null when the bounds cannot hold a finite transform.</returns>
    internal static MatrixTransform? CreateArrowTransform(Rect bounds, ScrollGlyph glyph)
    {
        var sideways = glyph is ScrollGlyph.LeftArrow or ScrollGlyph.RightArrow;
        var (glyphWidth, glyphHeight) = sideways ? (ArrowShort, ArrowLong) : (ArrowLong, ArrowShort);
        var matrix = default(Matrix);
        if (bounds.Width >= glyphWidth && bounds.Height >= glyphHeight)
        {
            matrix.Translate(bounds.X + (bounds.Width * Half) - (glyphWidth * Half), bounds.Y + (bounds.Height * Half) - (glyphHeight * Half));
            return new(matrix);
        }

        var widthScale = Math.Min(glyphWidth, bounds.Width) / glyphWidth;
        var heightScale = Math.Min(glyphHeight, bounds.Height) / glyphHeight;
        var x = ((bounds.X + (bounds.Width * Half)) / widthScale) - (glyphWidth * Half);
        var y = ((bounds.Y + (bounds.Height * Half)) / heightScale) - (glyphHeight * Half);
        if (!double.IsFinite(widthScale) || !double.IsFinite(heightScale) || !double.IsFinite(x) || !double.IsFinite(y))
        {
            return null;
        }

        matrix.Translate(x, y);
        matrix.Scale(widthScale, heightScale);
        return new(matrix);
    }

    /// <summary>Creates a frozen arrow: a chevron with a closed outline.</summary>
    /// <param name="start">The first corner.</param>
    /// <param name="corners">The other corners, in order.</param>
    /// <returns>The frozen geometry.</returns>
    private static PathGeometry CreateArrow(Point start, params ReadOnlySpan<Point> corners)
    {
        var figure = new PathFigure { StartPoint = start, IsClosed = true };
        foreach (var corner in corners)
        {
            figure.Segments.Add(new LineSegment(corner, true));
        }

        figure.Freeze();
        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        geometry.Freeze();
        return geometry;
    }
}
