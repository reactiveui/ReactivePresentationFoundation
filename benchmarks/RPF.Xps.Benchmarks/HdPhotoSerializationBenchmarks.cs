// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Xps.Packaging;
using System.Windows.Xps.Serialization;
using BenchmarkDotNet.Attributes;

namespace RPF.Xps.Benchmarks;

/// <summary>Measures HD Photo fallback through document serialization.</summary>
public class HdPhotoSerializationBenchmarks
{
    /// <summary>The prepared image visual.</summary>
    private DrawingVisual _visual = null!;

    /// <summary>Gets or sets the bitmap edge length.</summary>
    [Params(32, 256)]
    public int Size { get; set; }

    /// <summary>Creates a decoded frame with no file URI.</summary>
    [GlobalSetup]
    public void Setup()
    {
        const int Channels = 3;
        const int Dpi = 96;
        const byte Gray = 127;
        var pixels = new byte[Size * Size * Channels];
        Array.Fill(pixels, Gray);
        using var stream = new MemoryStream();
        var encoder = new WmpBitmapEncoder { Lossless = true };
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(Size, Size, Dpi, Dpi, PixelFormats.Bgr24, null, pixels, Size * Channels)));
        encoder.Save(stream);
        stream.Position = 0;
        var frame = new WmpBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        _visual = new();
        using var drawing = _visual.RenderOpen();
        drawing.DrawImage(frame, new(0, 0, Size, Size));
    }

    /// <summary>Writes the complete package, including fallback encoding.</summary>
    [Benchmark]
    public void SaveAsXaml()
    {
        using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        using var document = new XpsDocument(package);
        new XpsSerializationManager(new XpsPackagingPolicy(document), false).SaveAsXaml(_visual);
    }
}
