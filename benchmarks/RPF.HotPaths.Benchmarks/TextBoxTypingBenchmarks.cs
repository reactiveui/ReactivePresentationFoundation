// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;
using SkiaSharp;

namespace RPF.HotPaths.Benchmarks;

/// <summary>Measures typing into a text box followed by layout and a rendered frame.</summary>
public class TextBoxTypingBenchmarks
{
    /// <summary>The number of lines of the text.</summary>
    private const int Lines = 200;

    /// <summary>The width of the text box.</summary>
    private const int BoxWidth = 400;

    /// <summary>The height of the text box.</summary>
    private const int BoxHeight = 300;

    /// <summary>The typed text.</summary>
    private const string Typed = "x";

    /// <summary>The renderer reused for every frame.</summary>
    private readonly SkiaVisualRenderer _renderer = new();

    /// <summary>The edited text box.</summary>
    private TextBox _box = null!;

    /// <summary>The raster surface the frames draw into.</summary>
    private SKSurface _surface = null!;

    /// <summary>Creates and lays out the text box outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer ??= new SkiaTextMeasurer();
        var builder = new StringBuilder();
        for (var line = 0; line < Lines; line++)
        {
            _ = builder.Append("Pump operating normally on line ").Append(line).Append('\n');
        }

        _box = new() { Text = builder.ToString(), AcceptsReturn = true, Width = BoxWidth, Height = BoxHeight };
        _surface = SKSurface.Create(new SKImageInfo(BoxWidth, BoxHeight));
        LayOutAndRender();
        _box.CaretIndex = builder.Length >> 1;
        _ = TypeAndErase();
    }

    /// <summary>Releases the raster surface.</summary>
    [GlobalCleanup]
    public void Cleanup() => _surface.Dispose();

    /// <summary>Types a character and erases it, laying out and rendering after each key.</summary>
    /// <returns>The length of the text.</returns>
    [Benchmark]
    public int TypeAndErase()
    {
        _box.RaiseEvent(new TextCompositionEventArgs(Typed) { RoutedEvent = UIElement.TextInputEvent });
        LayOutAndRender();
        _box.RaiseEvent(new KeyEventArgs(Key.Back) { RoutedEvent = UIElement.KeyDownEvent });
        LayOutAndRender();
        return _box.Text.Length;
    }

    /// <summary>Updates the layout and draws the text box.</summary>
    private void LayOutAndRender()
    {
        _box.Measure(new(BoxWidth, BoxHeight));
        _box.Arrange(new(0, 0, BoxWidth, BoxHeight));
        _box.UpdateLayout();
        _renderer.Render(_box, _surface.Canvas);
    }
}
