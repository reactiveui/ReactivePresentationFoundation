// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;
using BenchmarkDotNet.Attributes;

namespace RPF.Xps.Benchmarks;

/// <summary>Measures the public serialization path including raster dimensions and placement.</summary>
public class EffectRasterizationBenchmarks
{
    /// <summary>The source visual.</summary>
    private DrawingVisual? _visual;

    /// <summary>Prepares deterministic raster output.</summary>
    [GlobalSetup]
    public void Setup()
    {
        const int width = 100;
        const int height = 50;
        const int radius = 5;
        ImageServices.VisualRasterizer = new TransparentRasterizer();
        _visual = new() { Effect = new BlurEffect { Radius = radius } };
        using var context = _visual.RenderOpen();
        context.DrawRectangle(Brushes.Red, null, new(0, 0, width, height));
    }

    /// <summary>Writes the effect resource and its page markup.</summary>
    [Benchmark]
    public void Serialize()
    {
        using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var document = new XpsDocument(package);
        new XpsSerializationManager(new XpsPackagingPolicy(document), false).SaveAsXaml(_visual!);
    }

    /// <summary>Provides deterministic transparent pixels while retaining raster buffer allocation.</summary>
    private sealed class TransparentRasterizer : IVisualRasterizer
    {
        /// <inheritdoc/>
        public void Rasterize(Visual visual, byte[] pixels, int pixelWidth, int pixelHeight, double dpiX, double dpiY) => pixels.AsSpan().Clear();
    }
}
