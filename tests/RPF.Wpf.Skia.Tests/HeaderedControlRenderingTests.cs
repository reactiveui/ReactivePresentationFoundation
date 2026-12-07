// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies header control pixels and visibility-sensitive hit testing.</summary>
public sealed class HeaderedControlRenderingTests
{
    /// <summary>The rendering surface extent.</summary>
    private const int Extent = 100;

    /// <summary>The color of the option marks of the Aero2 theme (RadioButton.Static.Glyph).</summary>
    private static readonly SKColor ThemeGlyph = new(0x21, 0x21, 0x21);

    /// <summary>Expanded content renders and hits; collapse prunes its subtree immediately.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollapsePrunesContentPixelsAndHitsWithoutChangingChildVisibility()
    {
        const int ContentY = 40;
        const int ContentX = 10;
        const int HeaderExtent = 20;
        var content = new Border { Background = Brushes.Red };
        var expander = new Expander { Header = new Border { Width = HeaderExtent, Height = HeaderExtent }, Content = content, IsExpanded = true };
        expander.Measure(new(Extent, Extent));
        expander.Arrange(new(0, 0, Extent, Extent));
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        var renderer = new SkiaVisualRenderer();
        canvas.Clear(SKColors.White);
        renderer.Render(expander, canvas);
        var expandedPixel = bitmap.GetPixel(ContentX, ContentY);
        var expandedHit = VisualHitTester.HitTest(expander, new(ContentX, ContentY));
        expander.IsExpanded = false;
        canvas.Clear(SKColors.White);
        renderer.Render(expander, canvas);
        await Assert.That(expandedPixel).IsEqualTo(SKColors.Red);
        await Assert.That(expandedHit).IsSameReferenceAs(content);
        await Assert.That(bitmap.GetPixel(ContentX, ContentY)).IsEqualTo(SKColors.White);

        // The point is over the dock panel of the theme template, which is no longer over the content.
        var collapsedHit = VisualHitTester.HitTest(expander, new(ContentX, ContentY));
        await Assert.That(collapsedHit).IsNotNull();
        await Assert.That(collapsedHit).IsNotSameReferenceAs(content);
        await Assert.That(content.Visibility).IsEqualTo(Visibility.Visible);
    }

    /// <summary>The group border and header are visibly distinct from its content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GroupBoxRendersHeaderAndBorder()
    {
        const int HeaderExtent = 20;
        const int HeaderX = 15;
        const int HeaderY = 5;
        const int BorderX = 1;
        const int BorderY = 60;
        var box = new GroupBox { Header = new Border { Width = HeaderExtent, Height = HeaderExtent, Background = Brushes.Red } };

        // As in WPF, the control takes its theme template once it is in a tree.
        var host = new StackPanel();
        _ = host.Children.Add(box);
        _ = box.ApplyTemplate();
        box.Measure(new(Extent, Extent));
        box.Arrange(new(0, 0, Extent, Extent));
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(box, canvas);
        await Assert.That(bitmap.GetPixel(HeaderX, HeaderY)).IsEqualTo(SKColors.Red);

        // The one pixel border of the theme is blended with the white edges that surround it, so it is a light tint of the border color.
        var border = bitmap.GetPixel(BorderX, BorderY);
        await Assert.That(border.Red).IsLessThan(byte.MaxValue);
        await Assert.That(border.Blue).IsGreaterThan(border.Red);
    }

    /// <summary>The radio indicator of the theme renders its selected mark in the glyph color of the theme, away from the corner.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RadioButtonRendersRoundSelectedIndicator()
    {
        const int Corner = 3;
        var radio = new RadioButton { IsChecked = true, Foreground = Brushes.Black };

        // As in WPF, a control that is in no tree and has no content takes its theme style when it is initialized.
        radio.BeginInit();
        radio.EndInit();
        radio.Measure(new(Extent, Extent));
        radio.Arrange(new(0, 0, Extent, Extent));
        var root = (Grid)VisualTreeHelper.GetChild(radio, 0);
        var border = (Border)VisualTreeHelper.GetChild(root, 0);
        await Assert.That(border.SnapsToDevicePixels).IsTrue();
        using var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
        new SkiaVisualRenderer().Render(radio, canvas);
        var glyphPixels = 0;
        for (var y = 0; y < Extent; y++)
        {
            for (var x = 0; x < Extent; x++)
            {
                glyphPixels += bitmap.GetPixel(x, y) == ThemeGlyph ? 1 : 0;
            }
        }

        await Assert.That(glyphPixels).IsGreaterThan(0);

        // WPF's antialiased ring partially covers this pixel; the selected glyph is darker.
        var corner = bitmap.GetPixel(Corner, Corner);
        await Assert.That(corner.Red).IsGreaterThan(ThemeGlyph.Red);
        await Assert.That(corner.Red).IsLessThan(byte.MaxValue);
    }
}
