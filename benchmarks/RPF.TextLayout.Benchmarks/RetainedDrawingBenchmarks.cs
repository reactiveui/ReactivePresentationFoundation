// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;
using SkiaSharp;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures the Skia renderer replaying a stable visual tree.</summary>
public class RetainedDrawingBenchmarks : IDisposable
{
    /// <summary>The size of each tile.</summary>
    private const int TileSize = 8;

    /// <summary>The renderer used across frame updates.</summary>
    private readonly SkiaVisualRenderer _renderer = new();

    /// <summary>The stable scene with mixed empty and painted visuals.</summary>
    private ContainerVisual? _scene;

    /// <summary>The raster target backing the drawing canvas.</summary>
    private SKBitmap? _bitmap;

    /// <summary>The drawing canvas.</summary>
    private SKCanvas? _canvas;

    /// <summary>Gets or sets the number of tiles along one axis.</summary>
    [Params(6, 16)]
    public int Tiles { get; set; }

    /// <summary>Creates a scene containing a painted rectangle and an empty grouping visual in each tile.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _scene = new();
        var size = Tiles * TileSize;
        _bitmap = new(size, size);
        _canvas = new(_bitmap);
        for (var row = 0; row < Tiles; row++)
        {
            for (var column = 0; column < Tiles; column++)
            {
                var group = new ContainerVisual();
                var tile = new DrawingVisual();
                using (var drawing = tile.RenderOpen())
                {
                    drawing.DrawRectangle(Brushes.SteelBlue, null, new(column * TileSize, row * TileSize, TileSize, TileSize));
                }

                _ = group.Children.Add(tile);
                _ = _scene.Children.Add(group);
            }
        }
    }

    /// <summary>Replays the scene into the raster target.</summary>
    [Benchmark]
    public void RenderRetainedTiles() => _renderer.Render(_scene!, _canvas!);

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
