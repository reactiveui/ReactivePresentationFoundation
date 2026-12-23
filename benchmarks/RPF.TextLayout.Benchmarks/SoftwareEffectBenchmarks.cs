// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Effects;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;
using SkiaSharp;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures unchanged and invalidated effect layers on a raster canvas.</summary>
public class SoftwareEffectBenchmarks : IDisposable
{
    /// <summary>The space reserved for the halo.</summary>
    private const int Padding = 24;

    /// <summary>Wide radius.</summary>
    private const int Wide = 12;

    /// <summary>Narrow radius.</summary>
    private const int Narrow = 6;

    /// <summary>Shadow displacement.</summary>
    private const int Depth = 5;

    /// <summary>Shadow angle.</summary>
    private const int Direction = 315;

    /// <summary>Shadow opacity.</summary>
    private const double Opacity = 0.5;

    /// <summary>The reusable renderer.</summary>
    private readonly SkiaVisualRenderer _renderer = new();

    /// <summary>The visual receiving the effect.</summary>
    private readonly DrawingVisual _scene = new();

    /// <summary>The destination pixels.</summary>
    private SKBitmap? _bitmap;

    /// <summary>The destination canvas.</summary>
    private SKCanvas? _canvas;

    /// <summary>Gets or sets the painted square size.</summary>
    [Params(16, 128)]
    public int Edge { get; set; }

    /// <summary>Gets or sets whether to render the shadow.</summary>
    [Params(false, true)]
    public bool Shadow { get; set; }

    /// <summary>Prepares the same geometry as the software reference.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var size = Edge + Padding + Padding;
        _bitmap = new(size, size);
        _canvas = new(_bitmap);
        using var drawing = _scene.RenderOpen();
        drawing.DrawRectangle(Brushes.Black, null, new(Padding, Padding, Edge, Edge));
        _scene.Effect = Shadow
            ? new DropShadowEffect { BlurRadius = Wide, ShadowDepth = Depth, Direction = Direction, Opacity = Opacity }
            : new BlurEffect { Radius = Wide };
    }

    /// <summary>Replays a stable effect.</summary>
    [Benchmark]
    public void Retained() => _renderer.Render(_scene, _canvas!);

    /// <summary>Changes the radius between successive frames.</summary>
    [Benchmark]
    public void Changed()
    {
        if (_scene.Effect is BlurEffect blur)
        {
            blur.Radius = blur.Radius >= Wide ? Narrow : Wide;
        }
        else if (_scene.Effect is DropShadowEffect shadow)
        {
            shadow.BlurRadius = shadow.BlurRadius >= Wide ? Narrow : Wide;
        }

        Retained();
    }

    /// <inheritdoc/>
    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Disposes raster resources.</summary>
    /// <param name="disposing">Whether managed owners are available.</param>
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
