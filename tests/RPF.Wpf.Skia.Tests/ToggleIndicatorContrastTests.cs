// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies the toggle indicators of the theme: the marks have the glyph color of the theme and the box has the background of the control, as in WPF.</summary>
[NotInParallel]
public sealed class ToggleIndicatorContrastTests
{
    /// <summary>The rendered control extent.</summary>
    private const int Extent = 40;

    /// <summary>The shared toggle label.</summary>
    private const string ChoiceText = "Choice";

    /// <summary>The fewest pixels the solid mark of an indeterminate checkbox covers.</summary>
    private const int MinimumIndeterminatePixels = 16;

    /// <summary>Samples the lower arm of the checked checkbox glyph.</summary>
    private const int CheckMarkX = 8;

    /// <summary>Samples the lower arm of the checked checkbox glyph.</summary>
    private const int CheckMarkY = 11;

    /// <summary>Renders the radio center where its selection mark is expected.</summary>
    private const int RadioMarkPixel = 10;

    /// <summary>The color of the option marks of the Aero2 theme (OptionMark.Static.Glyph).</summary>
    private static readonly SKColor ThemeGlyph = new(0x21, 0x21, 0x21);

    /// <summary>The dark surface used by the operations dashboard.</summary>
    private static readonly SKColor DashboardSurface = new(0x1B, 0x25, 0x42);

    /// <summary>A white label foreground does not make a checked checkbox mark disappear on white: the mark has the glyph color of the theme.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CheckedCheckBoxUsesVisibleMarkAgainstWhiteBackground()
    {
        var whiteForeground = Brushes.White;
        var checkBox = new CheckBox
        {
            Content = ChoiceText,
            IsChecked = true,
            Foreground = whiteForeground,
            Background = Brushes.White,
        };
        using var bitmap = RenderWithText(checkBox);

        await Assert.That(checkBox.Foreground).IsSameReferenceAs(whiteForeground);
        await Assert.That(CountPixels(bitmap, ThemeGlyph)).IsGreaterThan(0);
    }

    /// <summary>A checked checkbox remains unmistakable on the dashboard's dark surface: its box has the background of the control and its mark the glyph color of the theme.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CheckedCheckBoxUsesNativeLikeSelectionAgainstDarkHost()
    {
        var checkBox = new CheckBox
        {
            Content = ChoiceText,
            IsChecked = true,
            Foreground = Brushes.White,
            Background = Brushes.White,
        };
        using var bitmap = RenderWithText(checkBox, DashboardSurface);

        await Assert.That(CountPixels(bitmap, SKColors.White)).IsGreaterThan(0);
        await Assert.That(CountPixels(bitmap, ThemeGlyph)).IsGreaterThan(0);
    }

    /// <summary>A white label foreground does not make a selected radio mark disappear on white.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CheckedRadioButtonUsesVisibleMarkAgainstWhiteBackground()
    {
        var whiteForeground = Brushes.White;
        var radioButton = new RadioButton
        {
            Content = ChoiceText,
            IsChecked = true,
            Foreground = whiteForeground,
            Background = Brushes.White,
        };
        using var bitmap = RenderWithText(radioButton);

        await Assert.That(radioButton.Foreground).IsSameReferenceAs(whiteForeground);
        await Assert.That(CountPixels(bitmap, ThemeGlyph)).IsGreaterThan(0);
    }

    /// <summary>Unchecked controls omit the interior selection marks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UncheckedControlsDoNotRenderSelectionMarks()
    {
        using var checkBox = Render(new CheckBox { Background = Brushes.White });
        using var radioButton = Render(new RadioButton { Background = Brushes.White });

        await Assert.That(CountPixels(checkBox, ThemeGlyph)).IsEqualTo(0);
        await Assert.That(CountPixels(radioButton, ThemeGlyph)).IsEqualTo(0);
    }

    /// <summary>A dark background fills the box of the indicator, as in WPF, and the marks keep the glyph color of the theme; the label foreground is not changed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CheckedControlsUseVisibleMarksAgainstBlackBackground()
    {
        var blackForeground = Brushes.Black;
        var checkBox = new CheckBox { IsChecked = true, Foreground = blackForeground, Background = Brushes.Black };
        var radioButton = new RadioButton { IsChecked = true, Foreground = blackForeground, Background = Brushes.Black };
        using var checkBoxBitmap = Render(checkBox);
        using var radioButtonBitmap = Render(radioButton);

        await Assert.That(checkBox.Foreground).IsSameReferenceAs(blackForeground);
        await Assert.That(radioButton.Foreground).IsSameReferenceAs(blackForeground);
        await Assert.That(CountPixels(checkBoxBitmap, SKColors.Black)).IsGreaterThan(0);
        await Assert.That(CountPixels(checkBoxBitmap, ThemeGlyph)).IsGreaterThan(0);
        await Assert.That(CountPixels(radioButtonBitmap, SKColors.Black)).IsGreaterThan(0);
        await Assert.That(CountPixels(radioButtonBitmap, ThemeGlyph)).IsGreaterThan(0);
    }

    /// <summary>An indeterminate checkbox draws a visible mixed-state mark.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndeterminateCheckBoxUsesVisibleMarkAgainstWhiteBackground()
    {
        var checkBox = new CheckBox
        {
            IsChecked = null,
            Foreground = Brushes.White,
            Background = Brushes.White,
        };
        using var bitmap = Render(checkBox);

        await Assert.That(CountPixels(bitmap, ThemeGlyph)).IsGreaterThan(MinimumIndeterminatePixels);
    }

    /// <summary>A custom control template replaces the default checkbox indicator drawing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomTemplateOwnsCheckboxIndicatorRendering()
    {
        var checkBox = new CheckBox
        {
            IsChecked = true,
            Foreground = Brushes.White,
            Background = Brushes.White,
            Template = CreateWhiteTemplate(),
        };
        using var bitmap = Render(checkBox);

        await Assert.That(bitmap.GetPixel(CheckMarkX, CheckMarkY)).IsEqualTo(SKColors.White);
    }

    /// <summary>A custom control template replaces the default radio indicator drawing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomTemplateOwnsRadioIndicatorRendering()
    {
        var radioButton = new RadioButton
        {
            IsChecked = true,
            Foreground = Brushes.White,
            Background = Brushes.White,
            Template = CreateWhiteTemplate(),
        };
        using var bitmap = Render(radioButton);

        await Assert.That(bitmap.GetPixel(RadioMarkPixel, RadioMarkPixel)).IsEqualTo(SKColors.White);
    }

    /// <summary>Counts the pixels of a bitmap that have a color.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <param name="color">The color.</param>
    /// <returns>The number of pixels with exactly that color.</returns>
    private static int CountPixels(SKBitmap bitmap, SKColor color)
    {
        var count = 0;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                count += bitmap.GetPixel(x, y) == color ? 1 : 0;
            }
        }

        return count;
    }

    /// <summary>Measures and renders a text-bearing control with a temporary Skia measurer.</summary>
    /// <param name="control">The control to render.</param>
    /// <param name="surface">The optional canvas surface color.</param>
    /// <returns>The rendered bitmap.</returns>
    private static SKBitmap RenderWithText(Control control, SKColor? surface = null)
    {
        var previousMeasurer = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            return Render(control, surface);
        }
        finally
        {
            TextServices.Measurer = previousMeasurer;
        }
    }

    /// <summary>Measures and renders a control against a white surface.</summary>
    /// <param name="control">The control to render.</param>
    /// <param name="surface">The optional canvas surface color.</param>
    /// <returns>The rendered bitmap.</returns>
    private static SKBitmap Render(Control control, SKColor? surface = null)
    {
        // As in WPF, a control that is in no tree and has no content takes its theme style when it is initialized.
        if (!control.IsInitialized)
        {
            control.BeginInit();
            control.EndInit();
        }

        control.Measure(new(Extent, Extent));
        control.Arrange(new(0, 0, Extent, Extent));
        var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(surface ?? SKColors.White);
        new SkiaVisualRenderer().Render(control, canvas);
        return bitmap;
    }

    /// <summary>Creates a template whose white surface is unaffected by default indicator drawing.</summary>
    /// <returns>The white control template.</returns>
    private static ControlTemplate CreateWhiteTemplate() => new()
    {
        Factory = static _ => new Border { Width = Extent, Height = Extent, Background = Brushes.White },
    };
}
