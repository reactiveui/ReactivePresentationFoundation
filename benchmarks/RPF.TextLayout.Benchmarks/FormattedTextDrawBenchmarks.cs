// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;
using RPF.Presentation;
using RPF.Wpf.Skia;
using SkiaSharp;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures single-style formatted text with the Skia measurer: construction with its sizes, drawing into a drawing context, and its geometry.</summary>
public class FormattedTextDrawBenchmarks : IDisposable
{
    /// <summary>The em size of the text.</summary>
    private const double FontSize = 14;

    /// <summary>The number of times the sentence is repeated in the long text.</summary>
    private const int LongRepeats = 12;

    /// <summary>The width of the raster target.</summary>
    private const int TargetWidth = 1024;

    /// <summary>The height of the raster target.</summary>
    private const int TargetHeight = 32;

    /// <summary>The short text.</summary>
    private const string ShortText = "Hello world";

    /// <summary>One sentence of the long text.</summary>
    private const string Sentence = "The quick brown fox jumps over the lazy dog. ";

    /// <summary>The typeface of the text.</summary>
    private static readonly Typeface Face = new("DejaVu Sans");

    /// <summary>The renderer used across frames.</summary>
    private readonly SkiaVisualRenderer _renderer = new();

    /// <summary>The text, which is formatted and drawn once before the measured operations that reuse it.</summary>
    private FormattedText? _text;

    /// <summary>The characters of the text.</summary>
    private string _characters = ShortText;

    /// <summary>The measurer that was registered before the benchmark.</summary>
    private ITextMeasurer? _previous;

    /// <summary>A visual that draws the text, rendered once before the measured operations that render it again.</summary>
    private DrawingVisual? _visual;

    /// <summary>The raster target.</summary>
    private SKBitmap? _bitmap;

    /// <summary>The canvas over the raster target.</summary>
    private SKCanvas? _canvas;

    /// <summary>Gets or sets which text is measured: a short label or a long single line.</summary>
    [Params("Short", "Long")]
    public string Length { get; set; } = "Short";

    /// <summary>Registers the Skia measurer, as an application does, and prepares the text.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _previous = TextServices.Measurer;
        TextServices.Measurer = new SkiaTextMeasurer();
        _characters = string.Equals(Length, "Long", StringComparison.Ordinal) ? new System.Text.StringBuilder().Insert(0, Sentence, LongRepeats).ToString() : ShortText;
        _text = Create(_characters);
        using (var recorder = new DrawingRecorder())
        {
            recorder.DrawText(_text, new(0, 0));
        }

        _bitmap = new(TargetWidth, TargetHeight);
        _canvas = new(_bitmap);
        _visual = CreateVisual(_text);
        _renderer.Render(_visual, _canvas);
    }

    /// <summary>Constructs a text and reads its width and height.</summary>
    /// <returns>The sum of the sizes.</returns>
    [Benchmark]
    public double ConstructAndMeasure()
    {
        var text = Create(_characters);
        return text.Width + text.Height;
    }

    /// <summary>Constructs a text, reads its width and draws it once, as an element that renders new text does.</summary>
    /// <returns>The number of recorded commands.</returns>
    [Benchmark]
    public int ConstructMeasureAndDraw()
    {
        var text = Create(_characters);
        _ = text.Width;
        using var recorder = new DrawingRecorder();
        recorder.DrawText(text, new(0, 0));
        return recorder.Commands.Count;
    }

    /// <summary>Draws the same text again at the same origin, as a render pass of an unchanged element does.</summary>
    /// <returns>The number of recorded commands.</returns>
    [Benchmark]
    public int DrawAgain()
    {
        using var recorder = new DrawingRecorder();
        recorder.DrawText(_text!, new(0, 0));
        return recorder.Commands.Count;
    }

    /// <summary>Builds the geometry of the text.</summary>
    /// <returns>The geometry.</returns>
    [Benchmark]
    public Geometry BuildGeometry() => _text!.BuildGeometry(new(0, 0));

    /// <summary>Constructs a text, draws it into a visual and renders the visual, as the first frame of an element with new text does.</summary>
    [Benchmark]
    public void ConstructDrawAndRender() => _renderer.Render(CreateVisual(Create(_characters)), _canvas!);

    /// <summary>Renders the visual of the text again, as a frame of an unchanged element does.</summary>
    [Benchmark]
    public void RenderAgain() => _renderer.Render(_visual!, _canvas!);

    /// <summary>Restores the measurer and releases the raster target.</summary>
    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Restores the measurer and releases the raster target.</summary>
    /// <param name="disposing">Whether the managed owners are available.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        TextServices.Measurer = _previous;
        _canvas?.Dispose();
        _bitmap?.Dispose();
        _canvas = null;
        _bitmap = null;
    }

    /// <summary>Creates a text with the benchmark style.</summary>
    /// <param name="characters">The characters.</param>
    /// <returns>The text.</returns>
    private static FormattedText Create(string characters) =>
        new(characters, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, FontSize, Brushes.Black, 1);

    /// <summary>Creates a visual that draws a text at its top left.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The visual.</returns>
    private static DrawingVisual CreateVisual(FormattedText text)
    {
        var visual = new DrawingVisual();
        using var drawing = visual.RenderOpen();
        drawing.DrawText(text, new(0, 0));
        return visual;
    }
}
