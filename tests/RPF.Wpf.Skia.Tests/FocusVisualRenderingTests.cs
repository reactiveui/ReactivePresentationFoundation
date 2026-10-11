// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace RPF.Wpf.Skia.Tests;

/// <summary>Verifies focus cues are composed above content and honor input modality and null suppression.</summary>
[NotInParallel]
public sealed class FocusVisualRenderingTests
{
    /// <summary>The unmistakable cue stroke width.</summary>
    private const int CueThickness = 2;

    /// <summary>A custom cue appears after keyboard input and explicit null removes it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyboardOriginRendersCustomCueAndNullSuppressesIt()
    {
        const int extent = 40;
        var target = new Controls.Button
        {
            Background = Brushes.White,
            FocusVisualStyle = CreateCueStyle(),
        };
        target.Measure(new(extent, extent));
        target.Arrange(new(0, 0, extent, extent));

        // Programmatic focus preserves the last input modality; establish pointer input on this reused worker thread.
        target.DispatchPointerPressed(new(1, 1));
        target.DispatchPointerReleased(new(1, 1));
        _ = Keyboard.Focus(null);
        _ = target.Focus();

        using var programmatic = Render(target, extent);

        // A key reaches keyboard navigation through the input manager, as input from a host does.
        _ = InputManager.Current.ProcessInput(new KeyEventArgs(Key.Tab) { RoutedEvent = Keyboard.KeyDownEvent, Source = target });
        using var keyboard = Render(target, extent);
        target.FocusVisualStyle = null;
        using var suppressed = Render(target, extent);
        _ = Keyboard.Focus(null);

        await Assert.That(CountCuePixels(programmatic)).IsEqualTo(0);
        await Assert.That(CountCuePixels(keyboard)).IsGreaterThan(0);
        await Assert.That(CountCuePixels(suppressed)).IsEqualTo(0);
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

    /// <summary>Renders one arranged control to a transparent bitmap.</summary>
    /// <param name="target">The render root.</param>
    /// <param name="extent">The square surface extent.</param>
    /// <returns>The rendered bitmap.</returns>
    private static SKBitmap Render(Controls.Control target, int extent)
    {
        var bitmap = new SKBitmap(extent, extent);
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Transparent);
        new SkiaVisualRenderer().Render(target, canvas);
        return bitmap;
    }

    /// <summary>Checks the cyan cue color independently of channel ordering helpers.</summary>
    /// <param name="color">The raster color.</param>
    /// <returns>Whether the color is the cue stroke.</returns>
    private static bool IsCueColor(SKColor color) => color.Alpha == byte.MaxValue && color.Red == 0 && color.Green == byte.MaxValue && color.Blue == byte.MaxValue;

    /// <summary>Counts the unmistakable cue pixels across the complete render surface.</summary>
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
}
