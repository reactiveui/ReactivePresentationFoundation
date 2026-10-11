// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using BenchmarkDotNet.Attributes;

namespace RPF.JpegXr.Benchmarks;

/// <summary>
/// Measures <see cref="BitmapDecoder.Create(Stream, BitmapCreateOptions, BitmapCacheOption)"/> of a JPEG XR file in a stream that cannot seek, up to
/// the decoded first frame: the read of the stream, the dispatcher round trip of a late-bound decoder and the decode.
/// </summary>
public class NonSeekableStreamBenchmarks
{
    /// <summary>The bytes per BGR24 pixel.</summary>
    private const int BytesPerPixel = 3;

    /// <summary>The resolution of the source.</summary>
    private const double Dpi = 96;

    /// <summary>The width of the large image.</summary>
    private const int LargeWidth = 1024;

    /// <summary>The height of the large image.</summary>
    private const int LargeHeight = 768;

    /// <summary>The width of the small image.</summary>
    private const int SmallWidth = 64;

    /// <summary>The height of the small image.</summary>
    private const int SmallHeight = 48;

    /// <summary>The horizontal step of the synthetic pattern.</summary>
    private const int ColumnStep = 7;

    /// <summary>The vertical step of the synthetic pattern.</summary>
    private const int RowStep = 13;

    /// <summary>The encoded file.</summary>
    private byte[] _encoded = [];

    /// <summary>Gets or sets the image size: small is 64x48, large is 1024x768.</summary>
    [Params("small", "large")]
    public string Size { get; set; } = "small";

    /// <summary>Encodes the synthetic image.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var (width, height) = Size == "large" ? (LargeWidth, LargeHeight) : (SmallWidth, SmallHeight);
        var stride = width * BytesPerPixel;
        var pixels = new byte[stride * height];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < stride; x++)
            {
                pixels[(y * stride) + x] = (byte)((x * ColumnStep) + (y * RowStep));
            }
        }

        var encoder = new WmpBitmapEncoder { Lossless = true };
        encoder.Frames.Add(BitmapFrame.Create(BitmapSource.Create(width, height, Dpi, Dpi, PixelFormats.Bgr24, null, pixels, stride)));
        using var output = new MemoryStream();
        encoder.Save(output);
        _encoded = output.ToArray();
    }

    /// <summary>Creates the decoder, runs the dispatcher until the stream has been read and returns the width of the first frame.</summary>
    /// <returns>The width.</returns>
    [Benchmark]
    public int DecoderCreate()
    {
        var decoder = BitmapDecoder.Create(new ForwardOnlyStream(_encoded), BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        while (decoder.IsDownloading)
        {
            var frame = new DispatcherFrame();
            _ = Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () => frame.Continue = false);
            Dispatcher.PushFrame(frame);
        }

        return decoder.Frames[0].PixelWidth;
    }

    /// <summary>A stream over memory that reports no seeking.</summary>
    /// <param name="data">The bytes.</param>
    private sealed class ForwardOnlyStream(byte[] data) : MemoryStream(data, false)
    {
        /// <inheritdoc/>
        public override bool CanSeek => false;
    }
}
