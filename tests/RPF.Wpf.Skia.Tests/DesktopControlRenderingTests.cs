// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies desktop control behavior through retained raster output.</summary>
[NotInParallel]
public sealed partial class DesktopControlRenderingTests
{
    /// <summary>Equal-length secrets paint the same glyphs, while length and mask changes remain visible.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PasswordPaintsOnlyVisibleMaskGlyphs()
    {
        const int Width = 180;
        const int Height = 40;
        const int FontSize = 24;
        const int InteriorInset = 5;
        const int MinimumGlyphPixels = 20;
        var previous = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            var password = new PasswordBox
            {
                Password = "secret",
                FontSize = FontSize,
                Background = Brushes.White,
                Foreground = Brushes.Black,
            };
            using var first = Render(password, Width, Height);
            password.Password = "PUBLIC";
            using var second = Render(password, Width, Height);
            password.Password = "X";
            using var shorter = Render(password, Width, Height);
            password.Password = "PUBLIC";
            password.PasswordChar = '*';
            using var alternate = Render(password, Width, Height);
            var glyphPixels = CountDarkPixels(first, InteriorInset);
            await Assert.That(CountDifferentPixels(first, second)).IsEqualTo(0);
            await Assert.That(CountDifferentPixels(first, shorter)).IsGreaterThan(MinimumGlyphPixels);
            await Assert.That(CountDifferentPixels(first, alternate)).IsGreaterThan(MinimumGlyphPixels);
            await Assert.That(glyphPixels).IsGreaterThan(MinimumGlyphPixels);
        }
        finally
        {
            TextServices.Measurer = previous;
        }
    }

    /// <summary>Default button faces expose pressed and disabled states and leave the pressed face on release.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ButtonAndRepeatButtonPaintPressedDisabledAndReleasedFaces()
    {
        const int Width = 80;
        const int Height = 30;
        const int CenterX = Width / 2;
        const int CenterY = Height / 2;
        foreach (var button in (ButtonBase[])[new Button(), new RepeatButton()])
        {
            using var normal = Render(button, Width, Height);
            button.DispatchPointerPressed(new(CenterX, CenterY));
            using var pressed = Render(button, Width, Height);
            button.DispatchPointerReleased(new(CenterX, CenterY));
            using var released = Render(button, Width, Height);
            button.IsEnabled = false;
            using var disabled = Render(button, Width, Height);
            await Assert.That(pressed.GetPixel(CenterX, CenterY)).IsNotEqualTo(normal.GetPixel(CenterX, CenterY));
            await Assert.That(disabled.GetPixel(CenterX, CenterY)).IsNotEqualTo(normal.GetPixel(CenterX, CenterY));

            // The pointer is still over the button after the release, so the released face is the hover face of the theme, as in WPF.
            await Assert.That(CountDifferentPixels(pressed, released)).IsGreaterThan(0);
        }
    }
}
