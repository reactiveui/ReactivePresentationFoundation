// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Imaging/CachedBitmap.cs.
namespace System.Windows.Media.Imaging;

/// <summary>Follows a mutable source bitmap when the cache option is <see cref="BitmapCacheOption.None"/>, as WPF does by sharing the source of the imaging component.</summary>
public sealed partial class CachedBitmap
{
    /// <summary>Serializes the refresh of the snapshot from the live source.</summary>
    private readonly Lock _liveGate = new();

    /// <summary>The source whose later changes this bitmap shows, or null when the bitmap is a snapshot.</summary>
    private BitmapSource? _live;

    /// <summary>Whether the live source changed since the snapshot was taken.</summary>
    private volatile bool _liveStale;

    /// <summary>Whether an on-demand writeable source has yet to supply the first pixel read.</summary>
    private volatile bool _awaitingPixels;

    /// <summary>Temporary observer for a frozen on-demand cache before its first pixel read.</summary>
    private EventHandler? _pendingChange;

    /// <inheritdoc/>
    internal override byte[]? GetCopyPixelsOverride(Int32Rect region)
    {
        RealizeWriteablePixels();
        return base.GetCopyPixelsOverride(region);
    }

    /// <inheritdoc/>
    internal override byte[]? GetStoredPixels(PixelFormat format)
    {
        RealizeWriteablePixels();
        return base.GetStoredPixels(format);
    }

    /// <inheritdoc/>
    internal override void CopyBgraPixelsCore(Span<byte> destination)
    {
        RealizeWriteablePixels();
        base.CopyBgraPixelsCore(destination);
    }

    /// <inheritdoc/>
    internal override void EnsureImageCreated()
    {
        if (!_liveStale || _live is not { } live || !live.CheckAccess())
        {
            return;
        }

        lock (_liveGate)
        {
            if (!_liveStale)
            {
                return;
            }

            _liveStale = false;
            SetDeferredSnapshot(live);
        }
    }

    /// <summary>Arranges dispatcher-side publication for frozen caches of mutable pixels.</summary>
    internal override void PrepareFrozenSource()
    {
        if (_source is WriteableBitmap source)
        {
            if (_awaitingPixels)
            {
                SetDeferredSnapshot(Prepare(source, _createOptions, BitmapCacheOption.OnDemand));
                if (!source.IsFrozen)
                {
                    _pendingChange = new WeakSourceObserver(this).OnChanged;
                    source.Changed += _pendingChange;
                }
            }
            else if (_liveStale)
            {
                EnsureImageCreated();
            }
        }
    }

    /// <summary>Publishes updated pixels on the source dispatcher before a frozen cache is read elsewhere.</summary>
    private void SourceChanged()
    {
        if (!IsFrozen || _source is not WriteableBitmap source)
        {
            _liveStale = true;
            return;
        }

        lock (_liveGate)
        {
            if (_live is not null)
            {
                SetDeferredSnapshot(source);
            }
            else if (_awaitingPixels)
            {
                SetDeferredSnapshot(Prepare(source, _createOptions, BitmapCacheOption.OnDemand));
            }
        }
    }

    /// <summary>Captures the current writeable pixels only when a consumer requests pixel data.</summary>
    private void RealizeWriteablePixels()
    {
        if (!_awaitingPixels || _source is not { } source)
        {
            return;
        }

        lock (_liveGate)
        {
            if (_awaitingPixels)
            {
                CompleteFirstRead(source);

                _awaitingPixels = false;
            }
        }
    }

    /// <summary>Ends the temporary subscription once the first pixel read owns the snapshot.</summary>
    /// <param name="source">The writeable source.</param>
    private void CompleteFirstRead(BitmapSource source)
    {
        if (_pendingChange is { } pending)
        {
            // Off-dispatcher readers leave removal to the next source notification.
            if (source.CheckAccess() && !source.IsFrozen)
            {
                source.Changed -= pending;
            }

            _pendingChange = null;
        }
        else if (source.CheckAccess())
        {
            SetDeferredSnapshot(Prepare(source, _createOptions, BitmapCacheOption.OnDemand));
        }
    }

    /// <summary>Starts following a mutable source.</summary>
    /// <param name="source">The source that was cached with <see cref="BitmapCacheOption.None"/>.</param>
    private void FollowSource(BitmapSource source)
    {
        if (source.IsFrozen)
        {
            return;
        }

        _live = source;
        new WeakSourceObserver(this).Subscribe(source);
    }

    /// <summary>Forwards the changes of the source without keeping the bitmap alive.</summary>
    /// <param name="target">The bitmap that follows the source.</param>
    private sealed class WeakSourceObserver(CachedBitmap target)
    {
        /// <summary>The bitmap that follows the source; collected independently of the source.</summary>
        private readonly WeakReference<CachedBitmap> _target = new(target);

        /// <summary>Subscribes to the changes of the source.</summary>
        /// <param name="source">The unfrozen source.</param>
        internal void Subscribe(BitmapSource source) => source.Changed += OnChanged;

        /// <summary>Marks the bitmap stale, or removes the subscription when the bitmap is gone.</summary>
        /// <param name="sender">The changed source.</param>
        /// <param name="args">The change data.</param>
        internal void OnChanged(object? sender, EventArgs args)
        {
            if (_target.TryGetTarget(out var bitmap) && (bitmap._live is not null || bitmap._awaitingPixels))
            {
                bitmap.SourceChanged();
            }
            else if (sender is BitmapSource { IsFrozen: false } source)
            {
                source.Changed -= OnChanged;
            }
        }
    }
}
