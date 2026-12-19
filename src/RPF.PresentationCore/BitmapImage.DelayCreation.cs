// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Realizes delayed bitmap sources when their pixels or dimensions are requested.</summary>
public sealed partial class BitmapImage
{
    /// <summary>Serializes lazy creation, including access to frozen images from other threads.</summary>
    private readonly Lock _realizationGate = new();

    /// <summary>Whether the snapshot must be realized on access.</summary>
    private volatile bool _delayPending;

    /// <summary>A completed HTTP snapshot awaiting realization.</summary>
    private BitmapSource? _deferredSnapshot;

    /// <summary>The XPS origin captured when initialization ended.</summary>
    private Uri? _xpsOrigin;

    /// <inheritdoc/>
    internal override void EnsureImageCreated()
    {
        if (!_delayPending)
        {
            return;
        }

        lock (_realizationGate)
        {
            if (!_delayPending)
            {
                return;
            }

            RealizeDelayedImage();
            _delayPending = false;
        }

        PublishDecodeFailure();
    }

    /// <inheritdoc/>
    internal override void EnsureHeaderCreated()
    {
        if (!_delayPending)
        {
            return;
        }

        bool readHeader;
        lock (_realizationGate)
        {
            if (!_delayPending || _lazy is not null)
            {
                return;
            }

            readHeader = CanReadDelayedHeader();
            if (readHeader)
            {
                InsertInImageCache(LoadSnapshot(true), _decodeFailure is not null);
                _delayPending = _lazy is not null;
            }
        }

        if (readHeader)
        {
            PublishDecodeFailure();
            return;
        }

        EnsureImageCreated();
    }

    /// <summary>Tells whether the source of a delayed image is one whose header can be read without its pixels.</summary>
    /// <returns>True for a stream or a local, resource or package URI that is not downloaded and was not realized before.</returns>
    private bool CanReadDelayedHeader() =>
        _deferredSnapshot is null && _cacheOption != BitmapCacheOption.OnLoad && !IsDownloadSource();

    /// <summary>Tells whether the source is downloaded: over HTTP, or read off the dispatcher thread from a stream that cannot seek, as WPF reads it.</summary>
    /// <returns>True for an absolute HTTP or HTTPS URI source or a stream that cannot seek (a closed stream included).</returns>
    private bool IsDownloadSource() =>
        _streamSource is { } stream ? !stream.CanSeek : _uriSource is { IsAbsoluteUri: true } remote && remote.Scheme is "http" or "https";

    /// <summary>Creates the delayed snapshot or starts its HTTP request.</summary>
    private void RealizeDelayedImage()
    {
        if (_lazy is { } lazy)
        {
            RealizeLazy(lazy);
            return;
        }

        if (_deferredSnapshot is { } completed)
        {
            SetDeferredSnapshot(completed);
            _deferredSnapshot = null;
            if ((_createOptions & BitmapCreateOptions.PreservePixelFormat) != 0)
            {
                PreserveDeferredBmpNativeFormat();
            }

            return;
        }

        if (IsDownloadSource())
        {
            BeginDownload();
            return;
        }

        InsertInImageCache(LoadSnapshot(true), _decodeFailure is not null);
        if (_lazy is { } started)
        {
            RealizeLazy(started);
        }
    }
}
