// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.JpegXr.Benchmarks;

/// <summary>Loads a CMYK URI with the opposite pixel format preference from its cached image.</summary>
public class JpegXrCacheBenchmarks
{
    /// <summary>Keeps the decoded image alive in the weak URI cache.</summary>
    private BitmapImage? _first;

    /// <summary>Gets or sets whether the initial image retains its ink samples.</summary>
    [Params(false, true)]
    public bool PreserveFirst { get; set; }

    /// <summary>Primes the cache with the requested representation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var folder = Environment.GetEnvironmentVariable("RPF_JPEGXR_BENCH_DIR") ?? throw new InvalidOperationException("Set RPF_JPEGXR_BENCH_DIR to the JPEG XR fixtures folder.");
        ImageServices.Decoder = new JpegXrDisplayBenchmarks.UnusedDecoder();
        _first = Load(new(Path.Combine(folder, "fmt17.jxr")), PreserveFirst, BitmapCreateOptions.IgnoreImageCache);
    }

    /// <summary>Loads a second image from the same location.</summary>
    /// <returns>The selected pixel format.</returns>
    [Benchmark]
    public PixelFormat Reopen() => Load(_first!.UriSource!, !PreserveFirst, BitmapCreateOptions.None).Format;

    /// <summary>Loads an image synchronously.</summary>
    /// <param name="uri">Fixture location.</param>
    /// <param name="preserve">Whether to request CMYK.</param>
    /// <param name="options">Cache options.</param>
    /// <returns>The loaded image.</returns>
    private static BitmapImage Load(Uri uri, bool preserve, BitmapCreateOptions options)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.CreateOptions = preserve ? options | BitmapCreateOptions.PreservePixelFormat : options;
        image.UriSource = uri;
        image.EndInit();
        return image;
    }
}
