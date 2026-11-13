// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias aero;

using System.ComponentModel;
using System.Windows.Controls;
using DataGridHeaderBorder = aero::Microsoft.Windows.Themes.DataGridHeaderBorder;

namespace RPF.Themes.Tests;

/// <summary>Tests the Aero data grid header border.</summary>
public sealed class AeroDataGridHeaderBorderTests
{
    /// <summary>The width of the arranged header.</summary>
    private const double Width = 80;

    /// <summary>The height of the arranged header.</summary>
    private const double Height = 24;

    /// <summary>The desired width of the test child.</summary>
    private const double ChildWidth = 30;

    /// <summary>The desired height of the test child.</summary>
    private const double ChildHeight = 12;

    /// <summary>The horizontal padding the Aero theme adds to a column header.</summary>
    private const double ColumnPaddingWidth = 10;

    /// <summary>The vertical padding the Aero theme adds to a column header.</summary>
    private const double ColumnPaddingHeight = 8;

    /// <summary>The padding added to each dimension of a row header.</summary>
    private const double RowPadding = 6;

    /// <summary>The space a one pixel padding takes from a dimension.</summary>
    private const double SetPaddingBoth = 2;

    /// <summary>The rounding error allowed for a header drawn through a quarter-turn rotation.</summary>
    private const double RotationTolerance = 1e-9;

    /// <summary>The left padding of a pressed column header.</summary>
    private const double PressedLeft = 6;

    /// <summary>The top padding of a pressed column header.</summary>
    private const double PressedTop = 5;

    /// <summary>Verifies the property defaults.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        var header = new DataGridHeaderBorder();

        await Assert.That(header.IsHovered).IsFalse();
        await Assert.That(header.IsPressed).IsFalse();
        await Assert.That(header.IsClickable).IsTrue();
        await Assert.That(header.IsSelected).IsFalse();
        await Assert.That(header.SortDirection).IsNull();
        await Assert.That(header.Orientation).IsEqualTo(Orientation.Vertical);
        await Assert.That(header.SeparatorBrush).IsNull();
        await Assert.That(header.SeparatorVisibility).IsEqualTo(Visibility.Visible);
        await Assert.That(header.SnapsToDevicePixels).IsTrue();
    }

    /// <summary>Verifies the theme padding of column and row headers, the pressed shift, and that a set padding wins.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ThemePaddingSurroundsTheChild()
    {
        var unbounded = new Size(double.PositiveInfinity, double.PositiveInfinity);
        var column = new DataGridHeaderBorder { Child = NewChild() };
        column.Measure(unbounded);
        var row = new DataGridHeaderBorder { Orientation = Orientation.Horizontal, Child = NewChild() };
        row.Measure(unbounded);
        var padded = new DataGridHeaderBorder { Padding = new(1), Child = NewChild() };
        padded.Measure(unbounded);
        var pressedChild = NewChild();
        var pressed = new DataGridHeaderBorder { IsPressed = true, Child = pressedChild };
        pressed.Measure(new(Width, Height));
        pressed.Arrange(new(0, 0, Width, Height));
        var offset = pressedChild.TranslatePoint(default, pressed);

        await Assert.That(column.DesiredSize).IsEqualTo(new(ChildWidth + ColumnPaddingWidth, ChildHeight + ColumnPaddingHeight));
        await Assert.That(row.DesiredSize).IsEqualTo(new(ChildWidth + RowPadding, ChildHeight + RowPadding));
        await Assert.That(padded.DesiredSize).IsEqualTo(new(ChildWidth + SetPaddingBoth, ChildHeight + SetPaddingBoth));
        await Assert.That(new DataGridHeaderBorder().DesiredSize).IsEqualTo(default(Size));
        await Assert.That(offset.X).IsGreaterThanOrEqualTo(PressedLeft);
        await Assert.That(offset.Y).IsGreaterThanOrEqualTo(PressedTop);
    }

    /// <summary>Verifies the themed header fills its bounds in every state and orientation.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ThemedHeaderFillsItsBounds()
    {
        var normal = Render(new());
        var hovered = Render(new() { IsHovered = true });
        var pressed = Render(new() { IsPressed = true });
        var sorted = Render(new() { SortDirection = ListSortDirection.Ascending });
        var descending = Render(new() { SortDirection = ListSortDirection.Descending });
        var row = Render(new() { Orientation = Orientation.Horizontal, IsSelected = true });

        await Assert.That(normal!.Bounds).IsEqualTo(new(0, 0, Width, Height));
        await Assert.That(hovered!.Bounds).IsEqualTo(new(0, 0, Width, Height));
        await Assert.That(pressed!.Bounds).IsEqualTo(new(0, 0, Width, Height));
        await Assert.That(Math.Abs(row!.Bounds.Width - Width)).IsLessThan(RotationTolerance);
        await Assert.That(Math.Abs(row.Bounds.Height - Height)).IsLessThan(RotationTolerance);
        await Assert.That(CountDrawings(sorted!)).IsGreaterThan(CountDrawings(normal));
        await Assert.That(CountDrawings(descending!)).IsEqualTo(CountDrawings(sorted!));
        await Assert.That(CountDrawings(pressed)).IsGreaterThan(CountDrawings(hovered));
    }

    /// <summary>Verifies separators use the separator brush and can be hidden, and that a set brush switches to plain border drawing.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SeparatorsAndBorderModeFollowProperties()
    {
        var separated = Render(new() { SeparatorBrush = Brushes.Red });
        var hidden = Render(new() { SeparatorBrush = Brushes.Red, SeparatorVisibility = Visibility.Collapsed });
        var disabledHover = Render(new() { IsHovered = true, IsEnabled = false });
        var normal = Render(new());
        var plain = Render(new() { Background = Brushes.Green });

        await Assert.That(UsesColor(separated!, Colors.Red)).IsTrue();
        await Assert.That(UsesColor(hidden!, Colors.Red)).IsFalse();
        await Assert.That(CountDrawings(disabledHover!)).IsEqualTo(CountDrawings(normal!));
        await Assert.That(UsesColor(plain!, Colors.Green)).IsTrue();
        await Assert.That(CountDrawings(plain!)).IsEqualTo(1);
    }

    /// <summary>Creates a child with a fixed size.</summary>
    /// <returns>The child.</returns>
    private static Border NewChild() => new() { Width = ChildWidth, Height = ChildHeight };

    /// <summary>Arranges a header to the test size and records its drawing.</summary>
    /// <param name="header">The header to render.</param>
    /// <returns>The recorded drawing, or null when nothing was drawn.</returns>
    private static DrawingGroup? Render(DataGridHeaderBorder header)
    {
        header.Measure(new(Width, Height));
        header.Arrange(new(0, 0, Width, Height));
        using var recorder = new DrawingRecorder();
        header.RenderDrawing(recorder);
        return VisualTreeHelper.GetDrawing(header);
    }

    /// <summary>Counts the geometry drawings in a drawing.</summary>
    /// <param name="drawing">The drawing to search.</param>
    /// <returns>The number of geometry drawings.</returns>
    private static int CountDrawings(Drawing drawing)
    {
        if (drawing is GeometryDrawing)
        {
            return 1;
        }

        var count = 0;
        if (drawing is DrawingGroup group)
        {
            foreach (var child in group.Children)
            {
                count += CountDrawings(child);
            }
        }

        return count;
    }

    /// <summary>Determines whether a drawing fills anything with a solid brush of the given color.</summary>
    /// <param name="drawing">The drawing to search.</param>
    /// <param name="color">The color to find.</param>
    /// <returns>Whether the color is used.</returns>
    private static bool UsesColor(Drawing drawing, Color color)
    {
        if (drawing is GeometryDrawing geometry)
        {
            return geometry.Brush is SolidColorBrush fill && fill.Color == color;
        }

        if (drawing is not DrawingGroup group)
        {
            return false;
        }

        foreach (var child in group.Children)
        {
            if (UsesColor(child, color))
            {
                return true;
            }
        }

        return false;
    }
}
