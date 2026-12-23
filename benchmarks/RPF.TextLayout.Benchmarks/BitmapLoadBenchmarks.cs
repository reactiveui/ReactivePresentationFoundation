// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;
using RPF.Wpf.Skia;
using SkiaSharp;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures encoded bitmap loading through the first render.</summary>
public class BitmapLoadBenchmarks
{
    /// <summary>The input PNG quality.</summary>
    private const int PngQuality = 100;

    /// <summary>The source encoded PNG.</summary>
    private byte[] _encoded = [];

    /// <summary>The decoder retained for property access.</summary>
    private BitmapDecoder? _decoder;

    /// <summary>Gets or sets the source width and height.</summary>
    [Params(128, 1024)]
    public int Side { get; set; }

    /// <summary>Prepares a deterministic PNG and registers the production decoder.</summary>
    [GlobalSetup]
    public void Setup()
    {
        ImageServices.Decoder = new SkiaImageDecoder();
        using var bitmap = new SKBitmap(Side, Side);
        bitmap.Erase(SKColors.CornflowerBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, PngQuality);
        _encoded = data.ToArray();
        using var stream = new MemoryStream(_encoded, writable: false);
        _decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
    }

    /// <summary>Loads a decoder and obtains all installed codec metadata.</summary>
    /// <returns>The friendly name.</returns>
    [Benchmark]
    public string LoadCodecInfo()
    {
        using var stream = new MemoryStream(_encoded, writable: false);
        return BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).CodecInfo.FriendlyName;
    }

    /// <summary>Reads a property from the retained metadata snapshot.</summary>
    /// <returns>The friendly name.</returns>
    [Benchmark]
    public string CachedCodecInfo() => _decoder!.CodecInfo.FriendlyName;

    /// <summary>Loads the first frame and renders it with the Skia visual renderer.</summary>
    /// <returns>The top-left pixel of the rendered target.</returns>
    [Benchmark]
    public SKColor LoadAndRender()
    {
        using var stream = new MemoryStream(_encoded, writable: false);
        var image = new Image { Source = BitmapDecoder.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0] };
        image.Measure(new(Side, Side));
        image.Arrange(new(0, 0, Side, Side));
        using var bitmap = new SKBitmap(Side, Side);
        using var canvas = new SKCanvas(bitmap);
        new SkiaVisualRenderer().Render(image, canvas);
        return bitmap.GetPixel(0, 0);
    }
}
