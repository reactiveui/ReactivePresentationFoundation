// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures conversion of a tightly packed opaque BGR image with the system sRGB profile.</summary>
public class WicLayoutBenchmarks
{
    /// <summary>Prepared image.</summary>
    private BitmapSource? _source;

    /// <summary>Shared sRGB profile.</summary>
    private ColorContext? _profile;

    /// <summary>Destination scanlines.</summary>
    private byte[] _output = [];

    /// <summary>Gets or sets the side length in pixels.</summary>
    [Params(16, 256)]
    public int Side { get; set; }

    /// <summary>Repeats both sizes for EventPipe.</summary>
    /// <returns>A sampled output channel.</returns>
    public static int Profile()
    {
        const int Small = 16;
        const int Large = 256;
        const int Count = 3000;
        var result = 0;
        foreach (var side in new[] { Small, Large })
        {
            var benchmark = new WicLayoutBenchmarks { Side = side };
            benchmark.Setup();
            for (var i = 0; i < Count; i++)
            {
                result += benchmark.ConvertAndCopy();
            }
        }

        return result;
    }

    /// <summary>Creates the input and destination buffers outside timing.</summary>
    [GlobalSetup]
    public void Setup()
    {
        const int Dpi = 96;
        const int InputChannels = 3;
        const int OutputChannels = 4;
        var stride = Side * InputChannels;
        var input = new byte[Side * stride];
        for (var i = 0; i < input.Length; i++)
        {
            input[i] = unchecked((byte)i);
        }

        _source = BitmapSource.Create(Side, Side, Dpi, Dpi, PixelFormats.Bgr24, null, input, stride);
        _profile = new(PixelFormats.Bgra32);
        _output = new byte[Side * Side * OutputChannels];
    }

    /// <summary>Converts BGR24 to BGR32 and reads the resulting bytes.</summary>
    /// <returns>The first blue channel.</returns>
    [Benchmark]
    public byte ConvertAndCopy()
    {
        var converted = new ColorConvertedBitmap(_source!, _profile!, _profile!, PixelFormats.Bgr32);
        converted.CopyPixels(_output, _output.Length / Side, 0);
        return _output[0];
    }
}
