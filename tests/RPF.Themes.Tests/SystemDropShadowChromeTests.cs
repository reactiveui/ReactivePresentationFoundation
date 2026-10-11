// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
extern alias aero;

using SystemDropShadowChrome = aero::Microsoft.Windows.Themes.SystemDropShadowChrome;

namespace RPF.Themes.Tests;

/// <summary>Tests the drop shadow chrome shared by the theme assemblies.</summary>
public sealed class SystemDropShadowChromeTests
{
    /// <summary>The width of the arranged shadow.</summary>
    private const double Width = 40;

    /// <summary>The height of the arranged shadow.</summary>
    private const double Height = 30;

    /// <summary>The distance the shadow is offset from its element.</summary>
    private const double ShadowDepth = 5;

    /// <summary>The alpha of the default shadow color.</summary>
    private const byte DefaultAlpha = 0x71;

    /// <summary>A second, smaller corner radius used for uneven shadows.</summary>
    private const double SmallRadius = 2;

    /// <summary>A corner radius used for rounded shadows.</summary>
    private const double Radius = 4;

    /// <summary>The area the shadow covers: the element size offset by the shadow depth.</summary>
    private static readonly Rect ExpectedBounds = new(ShadowDepth, ShadowDepth, Width, Height);

    /// <summary>Verifies the default color and corner radius, and that invalid radii are rejected.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DefaultsAndValidationMatchWpf()
    {
        var chrome = new SystemDropShadowChrome();

        await Assert.That(chrome.Color).IsEqualTo(Color.FromArgb(DefaultAlpha, 0, 0, 0));
        await Assert.That(chrome.CornerRadius).IsEqualTo(default(CornerRadius));
        await Assert.That(() => chrome.CornerRadius = new(-1)).Throws<ArgumentException>();
        await Assert.That(() => chrome.CornerRadius = new(double.NaN)).Throws<ArgumentException>();
        await Assert.That(() => chrome.CornerRadius = new(double.PositiveInfinity)).Throws<ArgumentException>();
    }

    /// <summary>Verifies the shadow is drawn offset by its depth and covers the element size.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ShadowIsOffsetByItsDepth()
    {
        var square = Render(new());
        var rounded = Render(new() { CornerRadius = new(Radius) });
        var mixed = Render(new() { CornerRadius = new(Radius, 0, SmallRadius, 0), Color = Colors.Blue });

        await Assert.That(square!.Bounds).IsEqualTo(ExpectedBounds);
        await Assert.That(rounded!.Bounds).IsEqualTo(ExpectedBounds);
        await Assert.That(mixed!.Bounds).IsEqualTo(ExpectedBounds);
    }

    /// <summary>Verifies nothing is drawn for a transparent shadow or an empty element.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TransparentOrEmptyShadowDrawsNothing()
    {
        var transparent = Render(new() { Color = Colors.Transparent });
        var empty = new SystemDropShadowChrome();
        empty.Arrange(default);
        using var recorder = new DrawingRecorder();
        empty.RenderDrawing(recorder);

        await Assert.That(transparent).IsNull();
        await Assert.That(VisualTreeHelper.GetDrawing(empty)).IsNull();
    }

    /// <summary>Verifies changing the color redraws the shadow with the new color.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ColorChangeInvalidatesBrushes()
    {
        var chrome = new SystemDropShadowChrome();
        var first = Render(chrome);
        chrome.Color = Colors.Red;
        var second = Render(chrome);

        await Assert.That(first).IsNotNull();
        await Assert.That(second).IsNotNull();
        await Assert.That(ContainsColor(second!, Colors.Red)).IsTrue();
        await Assert.That(ContainsColor(first!, Colors.Red)).IsFalse();
    }

    /// <summary>Arranges a shadow to the test size and records its drawing.</summary>
    /// <param name="chrome">The shadow to render.</param>
    /// <returns>The recorded drawing, or null when nothing was drawn.</returns>
    private static DrawingGroup? Render(SystemDropShadowChrome chrome)
    {
        chrome.Measure(new(Width, Height));
        chrome.Arrange(new(0, 0, Width, Height));
        using var recorder = new DrawingRecorder();
        chrome.RenderDrawing(recorder);
        return VisualTreeHelper.GetDrawing(chrome);
    }

    /// <summary>Determines whether any solid brush in a drawing uses the given color.</summary>
    /// <param name="drawing">The drawing to search.</param>
    /// <param name="color">The color to find.</param>
    /// <returns>Whether the color is used.</returns>
    private static bool ContainsColor(Drawing drawing, Color color)
    {
        if (drawing is GeometryDrawing { Brush: SolidColorBrush brush })
        {
            return brush.Color == color;
        }

        if (drawing is not DrawingGroup group)
        {
            return false;
        }

        foreach (var child in group.Children)
        {
            if (ContainsColor(child, color))
            {
                return true;
            }
        }

        return false;
    }
}
