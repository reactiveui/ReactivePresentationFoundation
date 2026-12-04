// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Wpf.Skia.Tests;

/// <summary>
/// Verifies that the focus visual, which is an adorner when an adorner layer is above the focused element, draws the pixels that the renderer
/// draws for an element without a layer, and that it is drawn around a focused link.
/// </summary>
[NotInParallel]
public sealed class FocusVisualAdornerRenderingTests
{
    /// <summary>The unmistakable cue stroke width.</summary>
    private const int CueThickness = 2;

    /// <summary>The square extent of the arranged button.</summary>
    private const int Extent = 40;

    /// <summary>The width of the surface that shows the text.</summary>
    private const int TextWidth = 200;

    /// <summary>The height of the surface that shows the text.</summary>
    private const int TextHeight = 60;

    /// <summary>The font size of the text.</summary>
    private const double FontSize = 20;

    /// <summary>The address the test link navigates to.</summary>
    private const string LinkAddress = "https://example.com/";

    /// <summary>The previous process-wide text backend.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Installs the production measurement backend and clears focus.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        _ = Keyboard.Focus(null);
    }

    /// <summary>Restores the original backend and clears focus.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Keyboard.Focus(null);
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>A button in an adorner layer shows the same cue pixels as one the renderer draws itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AdornerDrawsTheSamePixelsAsTheRendererPath()
    {
        var bare = CreateButton();
        bare.Measure(new(Extent, Extent));
        bare.Arrange(new(0, 0, Extent, Extent));
        var decorated = CreateButton();
        var decorator = new System.Windows.Documents.AdornerDecorator { Child = decorated };
        decorator.Measure(new(Extent, Extent));
        decorator.Arrange(new(0, 0, Extent, Extent));

        ShowByKeyboard(bare);
        using var rendered = Render(bare, Extent, Extent);
        ShowByKeyboard(decorated);
        decorator.UpdateLayout();
        using var adorned = Render(decorator, Extent, Extent);

        await Assert.That(CountCuePixels(rendered)).IsGreaterThan(0);
        await Assert.That(CountCuePixels(adorned)).IsEqualTo(CountCuePixels(rendered));
        await Assert.That(Differences(rendered, adorned)).IsEqualTo(0);
    }

    /// <summary>A focused link has the cue drawn around its text, and the cue disappears when the focus moves away.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FocusedLinkHasTheCueDrawnAroundItsText()
    {
        var link = new Documents.Hyperlink(new Documents.Run("link")) { NavigateUri = new(LinkAddress), FocusVisualStyle = CreateCueStyle() };
        var block = new Controls.TextBlock { FontSize = FontSize, Width = TextWidth };
        block.Inlines.Add(new Documents.Run("ab "));
        block.Inlines.Add(link);
        var decorator = new System.Windows.Documents.AdornerDecorator { Child = block };
        decorator.Measure(new(TextWidth, TextHeight));
        decorator.Arrange(new(0, 0, TextWidth, TextHeight));
        _ = Keyboard.Focus(link);
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.Right) { RoutedEvent = Keyboard.KeyDownEvent, Source = link });
        decorator.UpdateLayout();
        using var shown = Render(decorator, TextWidth, TextHeight);
        _ = Keyboard.Focus(null);
        decorator.UpdateLayout();
        using var hidden = Render(decorator, TextWidth, TextHeight);

        await Assert.That(CountCuePixels(shown)).IsGreaterThan(0);
        await Assert.That(CountCuePixels(hidden)).IsEqualTo(0);
    }

    /// <summary>Creates a button with a cue that draws an unmistakable outline.</summary>
    /// <returns>The button.</returns>
    private static Controls.Button CreateButton() => new() { Background = Brushes.White, FocusVisualStyle = CreateCueStyle() };

    /// <summary>Focuses an element through the pointer first, as a reused worker thread has an unknown last device, and then by the keyboard.</summary>
    /// <param name="target">The element.</param>
    private static void ShowByKeyboard(Controls.Button target)
    {
        target.DispatchPointerPressed(new(1, 1));
        target.DispatchPointerReleased(new(1, 1));
        _ = Keyboard.Focus(null);
        _ = target.Focus();
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.Tab) { RoutedEvent = Keyboard.KeyDownEvent, Source = target });
    }

    /// <summary>Creates a focus cue whose template draws an unmistakable outline.</summary>
    /// <returns>The focus style.</returns>
    private static Style CreateCueStyle()
    {
        var template = new Controls.ControlTemplate
        {
            TargetType = typeof(Controls.Control),
            Factory = static _ => new Controls.Border
            {
                BorderBrush = new SolidColorBrush(Color.FromArgb(byte.MaxValue, 0, byte.MaxValue, byte.MaxValue)),
                BorderThickness = new(CueThickness),
            },
        };
        var style = new Style(typeof(Controls.Control));
        style.Setters.Add(new Setter(Controls.Control.TemplateProperty, template));
        return style;
    }

    /// <summary>Renders a root to a transparent bitmap.</summary>
    /// <param name="target">The render root.</param>
    /// <param name="width">The width of the surface.</param>
    /// <param name="height">The height of the surface.</param>
    /// <returns>The rendered bitmap.</returns>
    private static SKBitmap Render(Visual target, int width, int height)
    {
        var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap;
    }

    /// <summary>Checks the cyan cue color.</summary>
    /// <param name="color">The raster color.</param>
    /// <returns>Whether the color is the cue stroke.</returns>
    private static bool IsCueColor(SKColor color) => color.Alpha == byte.MaxValue && color.Red == 0 && color.Green == byte.MaxValue && color.Blue == byte.MaxValue;

    /// <summary>Counts the cue pixels across a surface.</summary>
    /// <param name="bitmap">The rendered surface.</param>
    /// <returns>The number of cue-colored pixels.</returns>
    private static int CountCuePixels(SKBitmap bitmap)
    {
        var count = 0;
        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (IsCueColor(bitmap.GetPixel(x, y)))
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>Counts the pixels that are cue pixels in one of two surfaces of the same size and not in the other.</summary>
    /// <param name="first">The first surface.</param>
    /// <param name="second">The second surface.</param>
    /// <returns>The number of pixels that only one surface shows as cue.</returns>
    private static int Differences(SKBitmap first, SKBitmap second)
    {
        var count = 0;
        for (var y = 0; y < first.Height; y++)
        {
            for (var x = 0; x < first.Width; x++)
            {
                if (IsCueColor(first.GetPixel(x, y)) != IsCueColor(second.GetPixel(x, y)))
                {
                    count++;
                }
            }
        }

        return count;
    }
}
