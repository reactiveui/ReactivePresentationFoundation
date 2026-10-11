// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using RPF.Presentation;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies retained overlays render and receive hits above a cached browser frame.</summary>
[NotInParallel]
public sealed partial class WebBrowserOverlayPixelTests
{
    /// <summary>The browser viewport width.</summary>
    private const int ViewportWidth = 120;

    /// <summary>The browser viewport height.</summary>
    private const int ViewportHeight = 80;

    /// <summary>The input background sample coordinates.</summary>
    private const int InputPixelX = 70;

    /// <summary>The input background sample vertical coordinate.</summary>
    private const int InputPixelY = 16;

    /// <summary>The button's non-text background sample coordinates.</summary>
    private const int ButtonPixelX = 70;

    /// <summary>The button background sample vertical coordinate.</summary>
    private const int ButtonPixelY = 64;

    /// <summary>The input hit sample coordinates.</summary>
    private const int InputHitX = 16;

    /// <summary>The input hit sample vertical coordinate.</summary>
    private const int InputHitY = 16;

    /// <summary>The button hit sample coordinates.</summary>
    private const int ButtonHitX = 16;

    /// <summary>The button hit sample vertical coordinate.</summary>
    private const int ButtonHitY = 50;

    /// <summary>The uncovered browser frame sample coordinates.</summary>
    private const int BrowserPixelX = 100;

    /// <summary>The browser frame sample vertical coordinate.</summary>
    private const int BrowserPixelY = 60;

    /// <summary>The input width.</summary>
    private const int InputWidth = 70;

    /// <summary>The input height.</summary>
    private const int InputHeight = 26;

    /// <summary>The input margin on each side.</summary>
    private const int InputMargin = 8;

    /// <summary>The Go button width.</summary>
    private const int ButtonWidth = 72;

    /// <summary>The Go button height.</summary>
    private const int ButtonHeight = 28;

    /// <summary>The Go button left margin.</summary>
    private const int ButtonLeftMargin = 8;

    /// <summary>The Go button top margin.</summary>
    private const int ButtonTopMargin = 42;

    /// <summary>The overlay controls' drawing order.</summary>
    private const int OverlayZIndex = 1;

    /// <summary>Verifies overlay fills remain visible above a browser added last.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ControlsRenderAboveCachedBrowserFrameAndRemainHitTestable()
    {
        var previousMeasurer = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            using var browser = new WebBrowser();
            browser.AttachBackend(new OverlayBrowserBackend());
            var root = new Grid();
            var input = new TextBox
            {
                Width = InputWidth,
                Height = InputHeight,
                Margin = new(InputMargin),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Background = Brushes.White,
                Text = "Search"
            };
            var goButton = new Button
            {
                Width = ButtonWidth,
                Height = ButtonHeight,
                Margin = new(ButtonLeftMargin, ButtonTopMargin, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Background = Brushes.White,
                Content = "Go"
            };
            Panel.SetZIndex(input, OverlayZIndex);
            Panel.SetZIndex(goButton, OverlayZIndex);
            _ = root.Children.Add(input);
            _ = root.Children.Add(goButton);
            _ = root.Children.Add(browser);
            root.Measure(new(ViewportWidth, ViewportHeight));
            root.Arrange(new(0, 0, ViewportWidth, ViewportHeight));
            using var bitmap = new SKBitmap(ViewportWidth, ViewportHeight);
            using var canvas = new SKCanvas(bitmap);
            new SkiaVisualRenderer().Render(root, canvas);
            await Assert.That(bitmap.GetPixel(InputPixelX, InputPixelY)).IsEqualTo(SKColors.White);
            await Assert.That(bitmap.GetPixel(ButtonPixelX, ButtonPixelY)).IsEqualTo(SKColors.White);
            await Assert.That(bitmap.GetPixel(BrowserPixelX, BrowserPixelY)).IsEqualTo(SKColors.Blue);
            var inputHit = VisualHitTester.HitTest(root, new(InputHitX, InputHitY));
            var buttonHit = VisualHitTester.HitTest(root, new(ButtonHitX, ButtonHitY));
            await Assert.That(FindAncestor<TextBox>(inputHit)).IsEqualTo(input);
            await Assert.That(FindAncestor<Button>(buttonHit)).IsEqualTo(goButton);
        }
        finally
        {
            TextServices.Measurer = previousMeasurer;
        }
    }

    /// <summary>Finds the nearest visual ancestor of the requested type.</summary>
    /// <typeparam name="T">The ancestor type to find.</typeparam>
    /// <param name="visual">The hit visual.</param>
    /// <returns>The nearest matching ancestor, or null.</returns>
    private static T? FindAncestor<T>(Visual? visual)
        where T : Visual
    {
        while (visual is not null)
        {
            if (visual is T match)
            {
                return match;
            }

            visual = visual.VisualParent;
        }

        return null;
    }
}
