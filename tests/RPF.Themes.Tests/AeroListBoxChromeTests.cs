// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias aero;

using System.Windows.Controls;
using ListBoxChrome = aero::Microsoft.Windows.Themes.ListBoxChrome;

namespace RPF.Themes.Tests;

/// <summary>Tests the Aero list box chrome.</summary>
public sealed class AeroListBoxChromeTests
{
    /// <summary>The width of the arranged chrome.</summary>
    private const double Width = 50;

    /// <summary>The height of the arranged chrome.</summary>
    private const double Height = 30;

    /// <summary>The desired width of the test child.</summary>
    private const double ChildWidth = 20;

    /// <summary>The desired height of the test child.</summary>
    private const double ChildHeight = 10;

    /// <summary>The space a one pixel border and its inner line take from a dimension.</summary>
    private const double DefaultFrame = 4;

    /// <summary>The number of outlines drawn when a state overlay is drawn over the border.</summary>
    private const int BorderAndOverlay = 2;

    /// <summary>A thicker border used for the non-uniform path.</summary>
    private const double ThickBorder = 3;

    /// <summary>The disabled border color of the Aero theme.</summary>
    private static readonly Color DisabledBorder = Color.FromRgb(0xAD, 0xB2, 0xB5);

    /// <summary>The disabled background color of the Aero theme.</summary>
    private static readonly Color DisabledBackground = Color.FromRgb(0xF4, 0xF4, 0xF4);

    /// <summary>Verifies the property defaults and that the properties share the control properties.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        var chrome = new ListBoxChrome();

        await Assert.That(chrome.Background).IsNull();
        await Assert.That(chrome.BorderBrush).IsNull();
        await Assert.That(chrome.BorderThickness).IsEqualTo(new(1));
        await Assert.That(chrome.RenderMouseOver).IsFalse();
        await Assert.That(chrome.RenderFocused).IsFalse();
        await Assert.That(ListBoxChrome.BackgroundProperty).IsSameReferenceAs(Control.BackgroundProperty);
        await Assert.That(ListBoxChrome.BorderThicknessProperty).IsSameReferenceAs(Border.BorderThicknessProperty);
    }

    /// <summary>Verifies the border and its inner line are reserved around the child, and nothing is reserved without a border.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LayoutReservesBorderAndInnerLine()
    {
        var framed = new ListBoxChrome { Child = new Border { Width = ChildWidth, Height = ChildHeight } };
        framed.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var borderless = new ListBoxChrome { BorderThickness = default, Child = new Border { Width = ChildWidth, Height = ChildHeight } };
        borderless.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var empty = new ListBoxChrome();
        empty.Measure(new(Width, Height));

        await Assert.That(framed.DesiredSize).IsEqualTo(new(ChildWidth + DefaultFrame, ChildHeight + DefaultFrame));
        await Assert.That(borderless.DesiredSize).IsEqualTo(new(ChildWidth, ChildHeight));
        await Assert.That(empty.DesiredSize).IsEqualTo(new(DefaultFrame, DefaultFrame));
    }

    /// <summary>Verifies each state draws the border overlay WPF uses for it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StatesDrawTheirOverlays()
    {
        var normal = Render(new() { Background = Brushes.White, BorderBrush = Brushes.Gray });
        var hover = Render(new() { Background = Brushes.White, BorderBrush = Brushes.Gray, RenderMouseOver = true });
        var focused = Render(new() { Background = Brushes.White, BorderBrush = Brushes.Gray, RenderMouseOver = true, RenderFocused = true });
        var disabled = Render(new() { Background = Brushes.White, BorderBrush = Brushes.Gray, IsEnabled = false });

        await Assert.That(normal!.Bounds).IsEqualTo(new(0, 0, Width, Height));
        await Assert.That(StrokeCount(normal)).IsEqualTo(1);
        await Assert.That(StrokeCount(hover!)).IsEqualTo(BorderAndOverlay);
        await Assert.That(StrokeCount(focused!)).IsEqualTo(BorderAndOverlay);
        await Assert.That(UsesColor(disabled!, DisabledBorder)).IsTrue();
        await Assert.That(UsesColor(disabled!, DisabledBackground)).IsTrue();
        await Assert.That(UsesColor(normal, DisabledBackground)).IsFalse();
    }

    /// <summary>Verifies a non-uniform border is filled as a ring and no border draws only the background.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task BorderShapesFollowThickness()
    {
        var thick = Render(new() { BorderBrush = Brushes.Gray, BorderThickness = new(ThickBorder, 1, ThickBorder, 1) });
        var borderless = Render(new() { Background = Brushes.White, BorderBrush = Brushes.Gray, BorderThickness = default });
        var nothing = Render(new() { BorderThickness = default });

        await Assert.That(thick!.Bounds).IsEqualTo(new(0, 0, Width, Height));
        await Assert.That(StrokeCount(thick)).IsEqualTo(0);
        await Assert.That(UsesColor(thick, Colors.Gray)).IsTrue();
        await Assert.That(UsesColor(borderless!, Colors.Gray)).IsFalse();
        await Assert.That(UsesColor(borderless!, Colors.White)).IsTrue();
        await Assert.That(nothing).IsNull();
    }

    /// <summary>Arranges a chrome to the test size and records its drawing.</summary>
    /// <param name="chrome">The chrome to render.</param>
    /// <returns>The recorded drawing, or null when nothing was drawn.</returns>
    private static DrawingGroup? Render(ListBoxChrome chrome)
    {
        chrome.Measure(new(Width, Height));
        chrome.Arrange(new(0, 0, Width, Height));
        using var recorder = new DrawingRecorder();
        chrome.RenderDrawing(recorder);
        return VisualTreeHelper.GetDrawing(chrome);
    }

    /// <summary>Counts the stroked outlines in a drawing.</summary>
    /// <param name="drawing">The drawing to search.</param>
    /// <returns>The number of geometry drawings that have a pen.</returns>
    private static int StrokeCount(Drawing drawing)
    {
        if (drawing is GeometryDrawing geometry)
        {
            return geometry.Pen is null ? 0 : 1;
        }

        var count = 0;
        if (drawing is DrawingGroup group)
        {
            foreach (var child in group.Children)
            {
                count += StrokeCount(child);
            }
        }

        return count;
    }

    /// <summary>Determines whether a drawing fills or strokes anything with a solid brush of the given color.</summary>
    /// <param name="drawing">The drawing to search.</param>
    /// <param name="color">The color to find.</param>
    /// <returns>Whether the color is used.</returns>
    private static bool UsesColor(Drawing drawing, Color color)
    {
        if (drawing is GeometryDrawing geometry)
        {
            return (geometry.Brush is SolidColorBrush fill && fill.Color == color) || (geometry.Pen?.Brush is SolidColorBrush stroke && stroke.Color == color);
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
