// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace MS.Internal.Automation;

/// <content>The rectangles that a range takes on the screen.</content>
internal sealed partial class FlowTextRangeAdaptor
{
    /// <inheritdoc/>
    public double[] GetBoundingRectangles()
    {
        Normalize();
        var surface = _adaptor.Surface;
        var area = surface.GetVisibleArea();
        if (surface.RenderScope is not { } scope || area.IsEmpty)
        {
            return [];
        }

        List<double> numbers = [];
        var text = surface.Text;
        var offset = _start;
        while (offset < _end && surface.TryGetLine(offset, out _, out var lineEnd) && lineEnd > offset)
        {
            var last = TrimLineBreak(text, offset, Math.Min(lineEnd, _end));
            AddRectangle(numbers, scope, surface.GetSpanRect(offset, last), area, last > offset);
            offset = Math.Min(lineEnd, _end);
        }

        return [.. numbers];
    }

    /// <summary>Moves the end of a stretch of one line before the line break that ends it.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">The start of the stretch.</param>
    /// <param name="end">The end of the stretch.</param>
    /// <returns>The end without the line break; not before the start.</returns>
    private static int TrimLineBreak(string text, int start, int end)
    {
        while (end > start && text[end - 1] is '\r' or '\n')
        {
            end--;
        }

        return end;
    }

    /// <summary>Adds a rectangle of one line, cut to the visible area and moved to the screen.</summary>
    /// <param name="numbers">Receives the left, top, width and height.</param>
    /// <param name="scope">The element whose coordinates the rectangle uses.</param>
    /// <param name="rectangle">The rectangle.</param>
    /// <param name="visible">The visible area.</param>
    /// <param name="hasText">Whether the stretch has characters.</param>
    private static void AddRectangle(List<double> numbers, UIElement scope, Rect rectangle, Rect visible, bool hasText)
    {
        if (!hasText || rectangle.IsEmpty)
        {
            return;
        }

        rectangle.Intersect(visible);
        if (rectangle.IsEmpty)
        {
            return;
        }

        var topLeft = FlowTextAdaptor.ClientToScreen(scope, rectangle.TopLeft);
        var bottomRight = FlowTextAdaptor.ClientToScreen(scope, rectangle.BottomRight);
        numbers.Add(topLeft.X);
        numbers.Add(topLeft.Y);
        numbers.Add(bottomRight.X - topLeft.X);
        numbers.Add(bottomRight.Y - topLeft.Y);
    }
}
