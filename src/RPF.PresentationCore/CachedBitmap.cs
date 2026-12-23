// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Caches the snapshot of an initialized bitmap source.</summary>
public sealed partial class CachedBitmap : BitmapSource
{
    /// <summary>The original bitmap whose dispatcher access applies when cloning the cache.</summary>
    private BitmapSource? _source;

    /// <summary>Conversion options to apply when realizing the source pixels.</summary>
    private BitmapCreateOptions _createOptions;

    /// <summary>Cache policy to reapply to the downloaded pixels.</summary>
    private BitmapCacheOption _downloadPolicy;

    /// <summary>Initializes a new instance of the <see cref="CachedBitmap"/> class.</summary>
    /// <param name="source">The initialized bitmap to snapshot.</param>
    /// <param name="createOptions">The creation options; without PreservePixelFormat a format the renderer cannot use is converted to the closest rendering format.</param>
    /// <param name="cacheOption">The cache mode; <see cref="BitmapCacheOption.None"/> takes the source as it is, without the color profile and format conversions, as WPF does.</param>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is null.</exception>
    /// <exception cref="InvalidOperationException">The source bitmap has not been initialized or belongs to another thread.</exception>
    public CachedBitmap(BitmapSource source, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)
    {
        ArgumentNullException.ThrowIfNull(source);
        source.VerifySnapshotInitialized();
        _source = source;
        InitializeFrom(Prepare(source, createOptions, cacheOption));
        _createOptions = createOptions;
        _awaitingPixels = cacheOption == BitmapCacheOption.OnDemand && source is WriteableBitmap { IsFrozen: false };
        ObserveDownload(source, cacheOption);
        if (cacheOption == BitmapCacheOption.None)
        {
            FollowSource(source);
        }
    }

    /// <summary>Initializes a new instance of the <see cref="CachedBitmap"/> class for cloning.</summary>
    private CachedBitmap()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CachedBitmap"/> class without retaining a source bitmap.</summary>
    /// <param name="snapshot">The pixel snapshot to copy.</param>
    private CachedBitmap(BitmapSource snapshot)
    {
        InitializeFrom(snapshot);
    }

    /// <summary>Copies the bitmap and its base values.</summary>
    /// <returns>The unfrozen copy.</returns>
    public new CachedBitmap Clone() => (CachedBitmap)base.Clone();

    /// <summary>Copies the bitmap and its current values.</summary>
    /// <returns>The unfrozen copy.</returns>
    public new CachedBitmap CloneCurrentValue() => (CachedBitmap)base.CloneCurrentValue();

    /// <summary>Creates a cache whose pixels are not tied to a source bitmap.</summary>
    /// <param name="snapshot">The raw snapshot.</param>
    /// <returns>The independently owned cache.</returns>
    internal static CachedBitmap FromRawSnapshot(BitmapSource snapshot) => new(snapshot);

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new CachedBitmap();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopySource((CachedBitmap)sourceFreezable, true);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopySource((CachedBitmap)sourceFreezable, true);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopySource((CachedBitmap)sourceFreezable, false);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopySource((CachedBitmap)sourceFreezable, false);
    }

    /// <summary>Applies the conversions that WPF performs when it caches a source: the embedded color profile of a decoded frame, then the closest rendering format.</summary>
    /// <param name="source">The source bitmap.</param>
    /// <param name="createOptions">The creation options; IgnoreColorProfile skips the profile and PreservePixelFormat skips the format conversion.</param>
    /// <param name="cacheOption">The cache mode; None returns the source as it is.</param>
    /// <returns>The bitmap whose pixels are cached.</returns>
    private static BitmapSource Prepare(BitmapSource source, BitmapCreateOptions createOptions, BitmapCacheOption cacheOption)
    {
        if (cacheOption == BitmapCacheOption.None)
        {
            return source;
        }

        var current = source;
        if (source is BitmapFrame { IsColorCorrected: false } frame && (createOptions & BitmapCreateOptions.IgnoreColorProfile) == 0)
        {
            current = ColorProfileConversion.Convert(source, ColorProfileConversion.FirstContext(frame.ColorContexts));
        }

        return (createOptions & BitmapCreateOptions.PreservePixelFormat) == 0 ? ToRenderingFormat(current) : current;
    }

    /// <summary>Forwards the pending download without making the cache itself a downloader.</summary>
    /// <param name="source">The source holding the placeholder.</param>
    /// <param name="policy">The requested cache policy.</param>
    private void ObserveDownload(BitmapSource source, BitmapCacheOption policy)
    {
        if (!source.IsDownloading)
        {
            return;
        }

        _downloadPolicy = policy;
        var link = new BitmapDownloadLink(this, static target => ((CachedBitmap)target).CompleteDownload());
        link.SetSource(source);
    }

    /// <summary>Replaces the placeholder before notifying consumers, including on a frozen copy.</summary>
    private void CompleteDownload()
    {
        var pixels = Prepare(_source!, _createOptions, _downloadPolicy);
        lock (_liveGate)
        {
            SetDeferredSnapshot(pixels);
            _liveStale = false;
        }

        RaiseDownloadCompleted();
    }

    /// <summary>Retains the original bitmap after verifying its dispatcher access.</summary>
    /// <param name="source">The bitmap cache being cloned.</param>
    /// <param name="follow">Whether a modifiable clone keeps showing the later changes of a live source.</param>
    private void CopySource(CachedBitmap source, bool follow)
    {
        BitmapSource? original = source._source;
        original?.VerifyAccess();
        _source = original;
        if (original is not null)
        {
            _createOptions = source._createOptions;
            if (source._awaitingPixels)
            {
                SetDeferredSnapshot(Prepare(original, _createOptions, BitmapCacheOption.OnLoad));
            }

            ObserveDownload(original, source._downloadPolicy);
        }

        if (source._live is { } live && (follow || live is WriteableBitmap))
        {
            FollowSource(live);
        }
    }
}
