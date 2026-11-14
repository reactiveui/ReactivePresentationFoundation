// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias classic;

using System.ComponentModel;
using System.Windows.Controls;
using DataGridHeaderBorder = classic::Microsoft.Windows.Themes.DataGridHeaderBorder;

namespace RPF.Themes.Tests;

/// <summary>Tests the Classic data grid header border.</summary>
public sealed class ClassicDataGridHeaderBorderTests
{
    /// <summary>The width of the arranged header.</summary>
    private const double Width = 80;

    /// <summary>The height of the arranged header.</summary>
    private const double Height = 24;

    /// <summary>The desired width of the test child.</summary>
    private const double ChildWidth = 30;

    /// <summary>The desired height of the test child.</summary>
    private const double ChildHeight = 12;

    /// <summary>The horizontal padding of a column header: three units before the content and fifteen after it.</summary>
    private const double ColumnPaddingWidth = 18;

    /// <summary>The padding added to each other dimension.</summary>
    private const double PlainPadding = 6;

    /// <summary>The number of drawings of a header with its edges: the face and four lines.</summary>
    private const int EdgeDrawings = 5;

    /// <summary>The space the two lines of an edge take.</summary>
    private const double TwoLines = 2;

    /// <summary>The position of the drawing before the last one, counted from the end.</summary>
    private const int SecondLast = 2;

    /// <summary>The size of a header too small for edges.</summary>
    private const double Tiny = 3;

    /// <summary>The bounds of the sort arrow before it is moved to the far end of the header.</summary>
    private static readonly Rect ArrowBounds = new(0, 0, 10, 5);

    /// <summary>Verifies the padding of column and row headers, which the theme leaves at the shared default.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultPaddingSurroundsTheChild()
    {
        var unbounded = new Size(double.PositiveInfinity, double.PositiveInfinity);
        var column = new DataGridHeaderBorder { Child = NewChild() };
        column.Measure(unbounded);
        var row = new DataGridHeaderBorder { Orientation = Orientation.Horizontal, Child = NewChild() };
        row.Measure(unbounded);

        await Assert.That(column.DesiredSize).IsEqualTo(new(ChildWidth + ColumnPaddingWidth, ChildHeight + PlainPadding));
        await Assert.That(row.DesiredSize).IsEqualTo(new(ChildWidth + PlainPadding, ChildHeight + PlainPadding));
    }

    /// <summary>Verifies a header at rest is a raised face in the system colors whose edge towards the next header needs a separator brush.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RestIsARaisedFaceInSystemColors()
    {
        var column = Flatten(Render(new()));
        var row = Flatten(Render(new() { Orientation = Orientation.Horizontal }));
        var separated = Flatten(Render(new() { SeparatorBrush = Brushes.Red }));
        var hidden = Flatten(Render(new() { SeparatorBrush = Brushes.Red, SeparatorVisibility = Visibility.Collapsed }));
        var tiny = Flatten(Render(new(), Tiny, Tiny));

        await Assert.That(column.Count).IsEqualTo(EdgeDrawings);
        await Assert.That(column[0].Brush).IsSameReferenceAs(SystemColors.ControlBrush);
        await Assert.That(BoundsOf(column[0])).IsEqualTo(new(0, 0, Width, Height));
        await Assert.That(column[1].Brush).IsSameReferenceAs(SystemColors.ControlLightBrush);
        await Assert.That(BoundsOf(column[1])).IsEqualTo(new(0, 0, 1, Height - 1));
        await Assert.That(column[^SecondLast].Brush).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(BoundsOf(column[^SecondLast])).IsEqualTo(new(1, Height - TwoLines, Width - TwoLines, 1));
        await Assert.That(column[^1].Brush).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
        await Assert.That(BoundsOf(column[^1])).IsEqualTo(new(0, Height - 1, Width, 1));
        await Assert.That(row.Count).IsEqualTo(EdgeDrawings);
        await Assert.That(BoundsOf(row[^1])).IsEqualTo(new(Width - 1, 0, 1, Height));
        await Assert.That(separated.Count).IsEqualTo(EdgeDrawings);
        await Assert.That(separated[^SecondLast].Brush).IsSameReferenceAs(Brushes.Red);
        await Assert.That(BoundsOf(separated[^SecondLast])).IsEqualTo(new(Width - 1, 0, 1, Height));
        await Assert.That(separated[^1].Brush).IsSameReferenceAs(SystemColors.ControlDarkDarkBrush);
        await Assert.That(hidden.Count).IsEqualTo(EdgeDrawings);
        await Assert.That(hidden[^SecondLast].Brush).IsSameReferenceAs(SystemColors.ControlDarkBrush);
        await Assert.That(tiny.Count).IsEqualTo(1);
    }

    /// <summary>Verifies a pressed header is sunken, only a header that can be clicked shows it, and a sorted header has an arrow at its far end.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PressedIsSunkenAndSortedHasAnArrow()
    {
        var pressed = Flatten(Render(new() { IsPressed = true }));
        var disabled = Flatten(Render(new() { IsPressed = true, IsEnabled = false }));
        var ascending = Flatten(Render(new() { SortDirection = ListSortDirection.Ascending }));
        var descending = Flatten(Render(new() { SortDirection = ListSortDirection.Descending }));
        var plain = Flatten(Render(new() { Background = Brushes.Green }));
        var darkEdges = 0;
        foreach (var edge in pressed[1..])
        {
            darkEdges += ReferenceEquals(edge.Brush, SystemColors.ControlDarkBrush) ? 1 : 0;
        }

        await Assert.That(pressed.Count).IsEqualTo(EdgeDrawings);
        await Assert.That(darkEdges).IsEqualTo(EdgeDrawings - 1);
        await Assert.That(disabled[1].Brush).IsSameReferenceAs(SystemColors.ControlLightBrush);
        await Assert.That(ascending.Count).IsEqualTo(EdgeDrawings + 1);
        await Assert.That(ascending[^1].Brush).IsSameReferenceAs(SystemParameters.HighContrast ? SystemColors.ControlTextBrush : SystemColors.GrayTextBrush);
        await Assert.That(BoundsOf(ascending[^1])).IsEqualTo(ArrowBounds);
        await Assert.That(BoundsOf(descending[^1])).IsEqualTo(ArrowBounds);
        await Assert.That(plain.Count).IsEqualTo(1);
        await Assert.That(plain[0].Brush).IsSameReferenceAs(Brushes.Green);
    }

    /// <summary>Creates a child with a fixed size.</summary>
    /// <returns>The child.</returns>
    private static Border NewChild() => new() { Width = ChildWidth, Height = ChildHeight };

    /// <summary>Arranges a header and records its drawing.</summary>
    /// <param name="header">The header to render.</param>
    /// <param name="width">The arranged width.</param>
    /// <param name="height">The arranged height.</param>
    /// <returns>The recorded drawing, or null when nothing was drawn.</returns>
    private static DrawingGroup? Render(DataGridHeaderBorder header, double width = Width, double height = Height)
    {
        header.Measure(new(width, height));
        header.Arrange(new(0, 0, width, height));
        using var recorder = new DrawingRecorder();
        header.RenderDrawing(recorder);
        return VisualTreeHelper.GetDrawing(header);
    }

    /// <summary>Lists the geometry drawings of a drawing in the order they were drawn.</summary>
    /// <param name="drawing">The drawing; may be null.</param>
    /// <returns>The geometry drawings.</returns>
    private static List<GeometryDrawing> Flatten(Drawing? drawing)
    {
        List<GeometryDrawing> found = [];
        Collect(drawing, found);
        return found;
    }

    /// <summary>Adds the geometry drawings of a drawing to a list.</summary>
    /// <param name="drawing">The drawing; may be null.</param>
    /// <param name="found">The list.</param>
    private static void Collect(Drawing? drawing, List<GeometryDrawing> found)
    {
        if (drawing is GeometryDrawing geometry)
        {
            found.Add(geometry);
            return;
        }

        if (drawing is not DrawingGroup group)
        {
            return;
        }

        foreach (var child in group.Children)
        {
            Collect(child, found);
        }
    }

    /// <summary>Gets the bounds of the shape of a drawing.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The bounds; empty when the drawing has no shape.</returns>
    private static Rect BoundsOf(GeometryDrawing drawing) => drawing.Geometry?.Bounds ?? default;
}
