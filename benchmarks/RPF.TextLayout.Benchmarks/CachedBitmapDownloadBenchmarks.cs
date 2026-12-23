// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures creating caches of a pending source and publishing the decoded image.</summary>
public class CachedBitmapDownloadBenchmarks
{
    /// <summary>The placeholder reused to initialize each source.</summary>
    private readonly BitmapSource _placeholder = Pixels(1);

    /// <summary>The downloaded row.</summary>
    private readonly BitmapSource _decoded = Pixels(128);

    /// <summary>The source notification entry point.</summary>
    private Action<BitmapSource> _complete = null!;

    /// <summary>The source snapshot update entry point.</summary>
    private Action<BitmapSource, BitmapSource> _replace = null!;

    /// <summary>The caches retained until publication.</summary>
    private CachedBitmap[] _caches = [];

    /// <summary>Gets or sets the number of caches observing the same download.</summary>
    [Params(1, 16)]
    public int Consumers { get; set; }

    /// <summary>Resolves source callbacks outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
        _complete = typeof(BitmapSource).GetMethod("RaiseDownloadCompleted", Flags)!.CreateDelegate<Action<BitmapSource>>();
        _replace = typeof(BitmapSource).GetMethod("ReplaceClonedSnapshot", Flags)!.CreateDelegate<Action<BitmapSource, BitmapSource>>();
        _caches = new CachedBitmap[Consumers];
    }

    /// <summary>Constructs caches and publishes one image without transport or decoding.</summary>
    /// <returns>The resulting width observed through the last cache.</returns>
    [Benchmark]
    public int Publish()
    {
        var source = new PendingSource(_placeholder);
        for (var index = 0; index < _caches.Length; index++)
        {
            _caches[index] = new(source, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        }

        _replace(source, _decoded);
        source.Finish();
        _complete(source);
        return _caches[^1].PixelWidth;
    }

    /// <summary>Creates a transparent source row.</summary>
    /// <param name="width">The number of pixels.</param>
    /// <returns>The row.</returns>
    private static BitmapSource Pixels(int width)
    {
        const int Dpi = 96;
        const int Channels = 4;
        var stride = width * Channels;
        return BitmapSource.Create(width, 1, Dpi, Dpi, PixelFormats.Bgra32, null, new byte[stride], stride);
    }

    /// <summary>A source that starts with a placeholder.</summary>
    private sealed class PendingSource : BitmapSource
    {
        /// <summary>Whether this source still holds the placeholder.</summary>
        private bool _pending = true;

        /// <summary>Initializes a new instance of the <see cref="PendingSource"/> class.</summary>
        /// <param name="placeholder">The initial row.</param>
        internal PendingSource(BitmapSource placeholder) => InitializeFrom(placeholder);

        /// <inheritdoc/>
        public override bool IsDownloading => _pending;

        /// <summary>Marks the source as complete.</summary>
        internal void Finish() => _pending = false;

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new PendingSource(this);
    }
}
