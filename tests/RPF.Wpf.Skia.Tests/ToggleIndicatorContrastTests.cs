// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies checked toggle indicators remain visible against their backgrounds.</summary>
[NotInParallel]
public sealed class ToggleIndicatorContrastTests
{
    /// <summary>The rendered control extent.</summary>
    private const int Extent = 40;

    /// <summary>Renders the checkbox mark where a check mark is expected.</summary>
    private const int CheckMarkPixel = 8;

    /// <summary>Renders the radio center where its selection mark is expected.</summary>
    private const int RadioMarkPixel = 10;

    /// <summary>Renders the upper portion of an indeterminate checkbox mark.</summary>
    private const int IndeterminateMarkY = 6;

    /// <summary>A white label foreground does not make a checked checkbox mark disappear on white.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CheckedCheckBoxUsesVisibleMarkAgainstWhiteBackground()
    {
        var whiteForeground = Brushes.White;
        var checkBox = new CheckBox
        {
            Content = "Choice",
            IsChecked = true,
            Foreground = whiteForeground,
            Background = Brushes.White,
        };
        using var bitmap = RenderWithText(checkBox);
        var mark = bitmap.GetPixel(CheckMarkPixel, CheckMarkPixel);

        await Assert.That(checkBox.Foreground).IsSameReferenceAs(whiteForeground);
        await Assert.That(mark).IsEqualTo(SKColors.Black);
    }

    /// <summary>A white label foreground does not make a selected radio mark disappear on white.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CheckedRadioButtonUsesVisibleMarkAgainstWhiteBackground()
    {
        var whiteForeground = Brushes.White;
        var radioButton = new RadioButton
        {
            Content = "Choice",
            IsChecked = true,
            Foreground = whiteForeground,
            Background = Brushes.White,
        };
        using var bitmap = RenderWithText(radioButton);
        var mark = bitmap.GetPixel(RadioMarkPixel, RadioMarkPixel);

        await Assert.That(radioButton.Foreground).IsSameReferenceAs(whiteForeground);
        await Assert.That(mark).IsEqualTo(SKColors.Black);
    }

    /// <summary>Unchecked controls omit the interior selection marks.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UncheckedControlsDoNotRenderSelectionMarks()
    {
        using var checkBox = Render(new CheckBox { Background = Brushes.White });
        using var radioButton = Render(new RadioButton { Background = Brushes.White });

        await Assert.That(checkBox.GetPixel(CheckMarkPixel, CheckMarkPixel)).IsEqualTo(SKColors.White);
        await Assert.That(radioButton.GetPixel(RadioMarkPixel, RadioMarkPixel)).IsEqualTo(SKColors.White);
    }

    /// <summary>Dark backgrounds select a light indicator without changing the label foreground.</summary>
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
        await Assert.That(checkBoxBitmap.GetPixel(CheckMarkPixel, CheckMarkPixel)).IsEqualTo(SKColors.White);
        await Assert.That(radioButtonBitmap.GetPixel(RadioMarkPixel, RadioMarkPixel)).IsEqualTo(SKColors.White);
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

        await Assert.That(bitmap.GetPixel(CheckMarkPixel, IndeterminateMarkY)).IsEqualTo(SKColors.Black);
        await Assert.That(bitmap.GetPixel(CheckMarkPixel, CheckMarkPixel)).IsEqualTo(SKColors.White);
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

        await Assert.That(bitmap.GetPixel(CheckMarkPixel, CheckMarkPixel)).IsEqualTo(SKColors.White);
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

    /// <summary>Measures and renders a text-bearing control with a temporary Skia measurer.</summary>
    /// <param name="control">The control to render.</param>
    /// <returns>The rendered bitmap.</returns>
    private static SKBitmap RenderWithText(Control control)
    {
        var previousMeasurer = TextServices.Measurer;
        try
        {
            TextServices.Measurer = new SkiaTextMeasurer();
            return Render(control);
        }
        finally
        {
            TextServices.Measurer = previousMeasurer;
        }
    }

    /// <summary>Measures and renders a control against a white surface.</summary>
    /// <param name="control">The control to render.</param>
    /// <returns>The rendered bitmap.</returns>
    private static SKBitmap Render(Control control)
    {
        control.Measure(new(Extent, Extent));
        control.Arrange(new(0, 0, Extent, Extent));
        var bitmap = new SKBitmap(Extent, Extent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);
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
