// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias aero;

using System.Windows.Controls;
using ButtonChrome = aero::Microsoft.Windows.Themes.ButtonChrome;

namespace RPF.Themes.Tests;

/// <summary>Tests the Aero button chrome.</summary>
public sealed class AeroButtonChromeTests
{
    /// <summary>The width of the arranged chrome.</summary>
    private const double Width = 60;

    /// <summary>The height of the arranged chrome.</summary>
    private const double Height = 24;

    /// <summary>The space the frame takes from each dimension of the child.</summary>
    private const double FrameSize = 4;

    /// <summary>The desired width of the test child.</summary>
    private const double ChildWidth = 20;

    /// <summary>The desired height of the test child.</summary>
    private const double ChildHeight = 10;

    /// <summary>A size too small to hold the frame.</summary>
    private const double TooSmall = 3;

    /// <summary>The hover border color of the Aero theme.</summary>
    private static readonly Color HoverBorder = Color.FromRgb(0x3C, 0x7F, 0xB1);

    /// <summary>The pressed border color of the Aero theme.</summary>
    private static readonly Color PressedBorder = Color.FromRgb(0x2C, 0x62, 0x8B);

    /// <summary>The disabled border color of the Aero theme.</summary>
    private static readonly Color DisabledBorder = Color.FromRgb(0xAD, 0xB2, 0xB5);

    /// <summary>The inner highlight color of the default button.</summary>
    private static readonly Color DefaultedHighlight = Color.FromArgb(0xF9, 0x00, 0xCC, 0xFF);

    /// <summary>Verifies the property defaults and that the brushes share the control properties.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultsMatchWpf()
    {
        var chrome = new ButtonChrome();

        await Assert.That(chrome.Background).IsNull();
        await Assert.That(chrome.BorderBrush).IsNull();
        await Assert.That(chrome.RenderDefaulted).IsFalse();
        await Assert.That(chrome.RenderMouseOver).IsFalse();
        await Assert.That(chrome.RenderPressed).IsFalse();
        await Assert.That(chrome.RoundCorners).IsTrue();
        await Assert.That(ButtonChrome.BackgroundProperty).IsSameReferenceAs(Control.BackgroundProperty);
        await Assert.That(ButtonChrome.BorderBrushProperty).IsSameReferenceAs(Border.BorderBrushProperty);
    }

    /// <summary>Verifies the frame adds four pixels around the child and is dropped from a dimension that is too small.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task LayoutReservesTheFrame()
    {
        var child = new Border { Width = ChildWidth, Height = ChildHeight };
        var chrome = new ButtonChrome { Child = child };
        chrome.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var desired = chrome.DesiredSize;
        chrome.Arrange(new(0, 0, Width, Height));
        var empty = new ButtonChrome();
        empty.Measure(new(TooSmall, Height));
        var narrow = new ButtonChrome { Child = new Border { Width = 1, Height = ChildHeight } };
        narrow.Measure(new(TooSmall, Height));

        await Assert.That(desired).IsEqualTo(new(ChildWidth + FrameSize, ChildHeight + FrameSize));
        await Assert.That(empty.DesiredSize).IsEqualTo(new(TooSmall, FrameSize));
        await Assert.That(narrow.DesiredSize.Height).IsEqualTo(ChildHeight + FrameSize);
        await Assert.That(narrow.DesiredSize.Width).IsLessThanOrEqualTo(TooSmall);
    }

    /// <summary>Verifies each state draws the overlays WPF uses for it.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StatesDrawTheirOverlays()
    {
        var normal = Render(new() { Background = Brushes.White, BorderBrush = Brushes.Gray });
        var hover = Render(new() { Background = Brushes.White, BorderBrush = Brushes.Gray, RenderMouseOver = true });
        var pressed = Render(new() { Background = Brushes.White, BorderBrush = Brushes.Gray, RenderMouseOver = true, RenderPressed = true });
        var defaulted = Render(new() { Background = Brushes.White, BorderBrush = Brushes.Gray, RenderDefaulted = true });
        var disabled = Render(new() { Background = Brushes.White, BorderBrush = Brushes.Gray, IsEnabled = false });
        var disabledSquare = Render(new() { Background = Brushes.White, BorderBrush = Brushes.Gray, IsEnabled = false, RoundCorners = false });

        await Assert.That(normal!.Bounds).IsEqualTo(new(0, 0, Width, Height));
        await Assert.That(UsesColor(normal, Colors.Gray)).IsTrue();
        await Assert.That(UsesColor(normal, HoverBorder)).IsFalse();
        await Assert.That(UsesColor(hover!, HoverBorder)).IsTrue();
        await Assert.That(UsesColor(pressed!, PressedBorder)).IsTrue();
        await Assert.That(UsesColor(pressed!, HoverBorder)).IsFalse();
        await Assert.That(UsesColor(defaulted!, DefaultedHighlight)).IsTrue();
        await Assert.That(UsesColor(disabled!, DisabledBorder)).IsTrue();
        await Assert.That(UsesColor(disabled!, Colors.Gray)).IsFalse();
        await Assert.That(disabledSquare).IsNull();
    }

    /// <summary>Verifies a state change redraws the chrome and square left corners still draw a border.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task StateChangesRedraw()
    {
        var chrome = new ButtonChrome { Background = Brushes.White, BorderBrush = Brushes.Gray, RoundCorners = false };
        var before = Render(chrome);
        chrome.RenderMouseOver = true;
        var after = Render(chrome);

        await Assert.That(UsesColor(before!, Colors.Gray)).IsTrue();
        await Assert.That(UsesColor(before!, HoverBorder)).IsFalse();
        await Assert.That(UsesColor(after!, HoverBorder)).IsTrue();
    }

    /// <summary>Arranges a chrome to the test size and records its drawing.</summary>
    /// <param name="chrome">The chrome to render.</param>
    /// <returns>The recorded drawing, or null when nothing was drawn.</returns>
    private static DrawingGroup? Render(ButtonChrome chrome)
    {
        chrome.Measure(new(Width, Height));
        chrome.Arrange(new(0, 0, Width, Height));
        using var recorder = new DrawingRecorder();
        chrome.RenderDrawing(recorder);
        return VisualTreeHelper.GetDrawing(chrome);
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
