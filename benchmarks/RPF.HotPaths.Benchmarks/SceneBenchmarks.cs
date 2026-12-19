// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;
using SkiaSharp;

namespace RPF.HotPaths.Benchmarks;

/// <summary>Measures layout and Skia rendering of a window-sized tree of controls.</summary>
public class SceneBenchmarks
{
    /// <summary>The width of the scene.</summary>
    private const int SceneWidth = 800;

    /// <summary>The narrower width that rewraps the controls.</summary>
    private const int NarrowWidth = 780;

    /// <summary>The height of the scene.</summary>
    private const int SceneHeight = 2000;

    /// <summary>The number of control kinds the scene cycles through.</summary>
    private const int Kinds = 3;

    /// <summary>The size of the small bordered rectangles.</summary>
    private const double BoxSize = 24;

    /// <summary>The renderer reused for every frame.</summary>
    private readonly SkiaVisualRenderer _renderer = new();

    /// <summary>The root of the scene, which hosts the adorner layer.</summary>
    private readonly AdornerDecorator _root = new();

    /// <summary>The animated brush shared by every bordered rectangle.</summary>
    private readonly SolidColorBrush _animated = new(Colors.Red);

    /// <summary>The raster surface the frames draw into.</summary>
    private SKSurface _surface = null!;

    /// <summary>Whether the scene uses the narrower width.</summary>
    private bool _narrow;

    /// <summary>The current animation step.</summary>
    private byte _step;

    /// <summary>Gets or sets the number of controls.</summary>
    [Params(500)]
    public int Controls { get; set; }

    /// <summary>Creates, lays out and renders the scene once outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        TextServices.Measurer ??= new SkiaTextMeasurer();
        var panel = new WrapPanel();
        for (var index = 0; index < Controls; index++)
        {
            var text = index.ToString(CultureInfo.InvariantCulture);
            UIElement child = (index % Kinds) switch
            {
                0 => new Button { Content = text },
                1 => new TextBlock { Text = text },
                _ => new Border { Width = BoxSize, Height = BoxSize, Background = _animated, BorderBrush = Brushes.Black, BorderThickness = new(1) },
            };
            _ = panel.Children.Add(child);
        }

        _surface = SKSurface.Create(new SKImageInfo(SceneWidth, SceneHeight));
        _root.Child = new Border { Background = Brushes.White, Child = panel };
        _ = Relayout();
        AdornerLayer.GetAdornerLayer(panel.Children[Kinds - 1])!.Add(new OutlineAdorner(panel.Children[Kinds - 1]));
        _ = Relayout();
        _ = Relayout();
        _ = AnimateBrush();
    }

    /// <summary>Releases the raster surface.</summary>
    [GlobalCleanup]
    public void Cleanup() => _surface.Dispose();

    /// <summary>Renders a frame of the unchanged scene.</summary>
    /// <returns>The width of the root.</returns>
    [Benchmark]
    public double Render()
    {
        LayOutAndRender();
        return _root.ActualWidth;
    }

    /// <summary>Changes the width so that every control is measured, arranged and rendered again.</summary>
    /// <returns>The width of the root.</returns>
    [Benchmark]
    public double Relayout()
    {
        _narrow = !_narrow;
        _root.Width = _narrow ? NarrowWidth : SceneWidth;
        LayOutAndRender();
        return _root.ActualWidth;
    }

    /// <summary>Changes the color of the shared mutable brush, as an animation does in each frame, and renders.</summary>
    /// <returns>The width of the root.</returns>
    [Benchmark]
    public double AnimateBrush()
    {
        _step++;
        _animated.Color = Color.FromRgb(_step, 0, 0);
        LayOutAndRender();
        return _root.ActualWidth;
    }

    /// <summary>Updates the layout and draws the scene.</summary>
    private void LayOutAndRender()
    {
        _root.Measure(new(SceneWidth, SceneHeight));
        _root.Arrange(new(0, 0, SceneWidth, SceneHeight));
        _root.UpdateLayout();
        _renderer.Render(_root, _surface.Canvas);
    }
}
