// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias aerolite;

using System.ComponentModel;
using System.Windows.Controls;
using DataGridHeaderBorder = aerolite::Microsoft.Windows.Themes.DataGridHeaderBorder;

namespace RPF.Themes.Tests;

/// <summary>Tests the AeroLite data grid header border.</summary>
public sealed class AeroLiteDataGridHeaderBorderTests
{
    /// <summary>The width of the arranged header.</summary>
    private const double Width = 80;

    /// <summary>The height of the arranged header.</summary>
    private const double Height = 24;

    /// <summary>The desired width of the test child.</summary>
    private const double ChildWidth = 30;

    /// <summary>The desired height of the test child.</summary>
    private const double ChildHeight = 12;

    /// <summary>The horizontal padding the theme adds to a column header.</summary>
    private const double ColumnPaddingWidth = 10;

    /// <summary>The vertical padding the theme adds to a column header.</summary>
    private const double ColumnPaddingHeight = 8;

    /// <summary>The padding added to each dimension of a row header.</summary>
    private const double RowPadding = 6;

    /// <summary>The rounding error allowed for a header drawn through a quarter-turn rotation.</summary>
    private const double RotationTolerance = 1e-9;

    /// <summary>The number of drawings of a column header at rest: the fill, the last separator, and the ones above and below.</summary>
    private const int RestDrawings = 4;

    /// <summary>The number of drawings of a column header under the pointer, which gets its first separator too.</summary>
    private const int ActiveDrawings = 5;

    /// <summary>The width of a header too narrow for a sort arrow.</summary>
    private const double NarrowWidth = 14;

    /// <summary>The fill at rest.</summary>
    private static readonly Color RestFill = Color.FromRgb(0xFF, 0xFF, 0xFF);

    /// <summary>The fill under the pointer.</summary>
    private static readonly Color HoverFill = Color.FromRgb(0xBC, 0xEC, 0xFC);

    /// <summary>The fill while pressed.</summary>
    private static readonly Color PressedFill = Color.FromRgb(0x85, 0xD2, 0xF5);

    /// <summary>The separator at rest.</summary>
    private static readonly Color RestSide = Color.FromRgb(0xDE, 0xDF, 0xE1);

    /// <summary>The separator under the pointer.</summary>
    private static readonly Color HoverSide = Color.FromRgb(0x69, 0xBB, 0xE3);

    /// <summary>The separator while pressed.</summary>
    private static readonly Color PressedSide = Color.FromRgb(0x4F, 0x90, 0xAE);

    /// <summary>The bounds of the ascending sort arrow before it is moved to the top middle of the header.</summary>
    private static readonly Rect ArrowBounds = new(0, 0, 8, 4);

    /// <summary>Verifies the theme padding of column and row headers.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ThemePaddingSurroundsTheChild()
    {
        var unbounded = new Size(double.PositiveInfinity, double.PositiveInfinity);
        var column = new DataGridHeaderBorder { Child = NewChild() };
        column.Measure(unbounded);
        var row = new DataGridHeaderBorder { Orientation = Orientation.Horizontal, Child = NewChild() };
        row.Measure(unbounded);

        await Assert.That(column.DesiredSize).IsEqualTo(new(ChildWidth + ColumnPaddingWidth, ChildHeight + ColumnPaddingHeight));
        await Assert.That(row.DesiredSize).IsEqualTo(new(ChildWidth + RowPadding, ChildHeight + RowPadding));
    }

    /// <summary>Verifies each state has the flat fill and the separators of the theme, and only a header that can be clicked shows the pointer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StatesUseTheFlatColorsOfTheTheme()
    {
        var rest = Flatten(Render(new()));
        var hovered = Flatten(Render(new() { IsHovered = true }));
        var pressed = Flatten(Render(new() { IsHovered = true, IsPressed = true }));
        var disabled = Flatten(Render(new() { IsHovered = true, IsEnabled = false }));
        var notClickable = Flatten(Render(new() { IsPressed = true, IsClickable = false }));

        await Assert.That(ColorOf(rest[0])).IsEqualTo(RestFill);
        await Assert.That(ColorOf(rest[1])).IsEqualTo(RestSide);
        await Assert.That(rest.Count).IsEqualTo(RestDrawings);
        await Assert.That(rest[0].Bounds).IsEqualTo(new(0, 0, Width, Height));
        await Assert.That(rest[1].Bounds).IsEqualTo(new(Width - 1, 0, 1, Height));
        await Assert.That(ColorOf(hovered[0])).IsEqualTo(HoverFill);
        await Assert.That(ColorOf(hovered[1])).IsEqualTo(HoverSide);
        await Assert.That(hovered.Count).IsEqualTo(ActiveDrawings);
        await Assert.That(hovered[1].Bounds).IsEqualTo(new(-1, 0, 1, Height));
        await Assert.That(ColorOf(pressed[0])).IsEqualTo(PressedFill);
        await Assert.That(ColorOf(pressed[1])).IsEqualTo(PressedSide);
        await Assert.That(ColorOf(disabled[0])).IsEqualTo(RestFill);
        await Assert.That(ColorOf(notClickable[0])).IsEqualTo(RestFill);
    }

    /// <summary>Verifies the sort arrow, the separator brush, hidden separators, the row header and the plain border mode.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ArrowSeparatorsAndOrientationFollowProperties()
    {
        var ascending = Flatten(Render(new() { SortDirection = ListSortDirection.Ascending }));
        var descending = Flatten(Render(new() { SortDirection = ListSortDirection.Descending }));
        var narrow = Flatten(Render(new() { SortDirection = ListSortDirection.Ascending }, NarrowWidth));
        var separated = Flatten(Render(new() { SeparatorBrush = Brushes.Red }));
        var hidden = Flatten(Render(new() { SeparatorBrush = Brushes.Red, SeparatorVisibility = Visibility.Collapsed }));
        var row = Render(new() { Orientation = Orientation.Horizontal });
        var plain = Flatten(Render(new() { Background = Brushes.Green }));

        await Assert.That(ascending.Count).IsEqualTo(RestDrawings + 1);
        await Assert.That(ColorOf(ascending[^1])).IsEqualTo(Colors.Black);
        await Assert.That(ascending[^1].Bounds).IsEqualTo(ArrowBounds);
        await Assert.That(descending[^1].Bounds).IsEqualTo(ArrowBounds);
        await Assert.That(narrow.Count).IsEqualTo(RestDrawings);
        await Assert.That(ColorOf(separated[1])).IsEqualTo(Colors.Red);
        await Assert.That(hidden.Count).IsEqualTo(1);
        await Assert.That(Flatten(row).Count).IsEqualTo(RestDrawings);
        await Assert.That(Math.Abs(row!.Bounds.Width - Width)).IsLessThan(RotationTolerance);
        await Assert.That(plain.Count).IsEqualTo(1);
        await Assert.That(ColorOf(plain[0])).IsEqualTo(Colors.Green);
    }

    /// <summary>Creates a child with a fixed size.</summary>
    /// <returns>The child.</returns>
    private static Border NewChild() => new() { Width = ChildWidth, Height = ChildHeight };

    /// <summary>Arranges a header and records its drawing.</summary>
    /// <param name="header">The header to render.</param>
    /// <param name="width">The arranged width.</param>
    /// <returns>The recorded drawing, or null when nothing was drawn.</returns>
    private static DrawingGroup? Render(DataGridHeaderBorder header, double width = Width)
    {
        header.Measure(new(width, Height));
        header.Arrange(new(0, 0, width, Height));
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

    /// <summary>Gets the color a drawing is filled with.</summary>
    /// <param name="drawing">The drawing.</param>
    /// <returns>The color; transparent when the fill is no solid brush.</returns>
    private static Color ColorOf(GeometryDrawing drawing) => drawing.Brush is SolidColorBrush fill ? fill.Color : Colors.Transparent;
}
