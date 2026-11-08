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
    }

    /// <summary>Creates the delayed snapshot or starts its HTTP request.</summary>
    private void RealizeDelayedImage()
    {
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

        if (_streamSource is null && _uriSource is { IsAbsoluteUri: true } remote && remote.Scheme is "http" or "https")
        {
            BeginHttpDownload(remote);
            return;
        }

        byte[] bytes;
        if (_streamSource is { } stream)
        {
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            bytes = buffer.ToArray();
        }
        else
        {
            bytes = ReadUriBytes(_uriSource!, _xpsOrigin);
        }

        IImageDecoder decoder = ImageServices.Decoder;
        var decoded = decoder is IImageDecoderWithOptions withOptions ? withOptions.Decode(bytes, _createOptions) : decoder.Decode(bytes);
        SetDeferredSnapshot(decoded);
        if ((_createOptions & BitmapCreateOptions.PreservePixelFormat) == 0)
        {
            return;
        }

        PreserveDeferredBmpNativeFormat();
    }
}
