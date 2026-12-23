// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;
using SkiaSharp;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures repeated draws of a cached visual brush.</summary>
public class VisualBrushCacheBenchmarks : IDisposable
{
    /// <summary>The size of each tile.</summary>
    private const int TileSize = 8;

    /// <summary>The renderer used across frame updates.</summary>
    private readonly SkiaVisualRenderer _renderer = new();

    /// <summary>The rectangle painted by the brush.</summary>
    private DrawingVisual? _scene;

    /// <summary>The raster target backing the drawing canvas.</summary>
    private SKBitmap? _bitmap;

    /// <summary>The drawing canvas.</summary>
    private SKCanvas? _canvas;

    /// <summary>Gets or sets the number of rectangles in the visual brush.</summary>
    [Params(6, 16)]
    public int Tiles { get; set; }

    /// <summary>Builds the source visual and enables cache reuse.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _scene = new();
        var size = Tiles * TileSize;
        _bitmap = new(size, size);
        _canvas = new(_bitmap);
        DrawingVisual source = new();
        using (var drawing = source.RenderOpen())
        {
            for (var i = 0; i < Tiles; i++)
            {
                drawing.DrawRectangle(Brushes.SteelBlue, null, new(i * TileSize, 0, TileSize, TileSize));
            }
        }

        VisualBrush brush = new(source);
        RenderOptions.SetCachingHint(brush, CachingHint.Cache);
        using var target = _scene.RenderOpen();
        target.DrawRectangle(brush, null, new(0, 0, size, TileSize));
    }

    /// <summary>Replays the scene into the raster target.</summary>
    [Benchmark]
    public void RenderCachedVisual() => _renderer.Render(_scene!, _canvas!);

    /// <inheritdoc/>
    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Releases the native drawing resources.</summary>
    /// <param name="disposing">Whether the managed owners are available.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _canvas?.Dispose();
            _bitmap?.Dispose();
            _canvas = null;
            _bitmap = null;
        }
    }
}
