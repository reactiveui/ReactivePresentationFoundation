// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Imaging/BitmapImage.cs.

namespace System.Windows.Media.Imaging;

/// <content>Shares the decoded data of images that were created from the same URI.</content>
public sealed partial class BitmapImage
{
    /// <summary>Loads the snapshot of the source: from the image cache when an image of the same URI is in it, otherwise by decoding.</summary>
    /// <param name="deferred">Whether the snapshot is installed as a deferred snapshot.</param>
    /// <returns>The URI the image is entered under, or null when the snapshot came from the cache or from a stream.</returns>
    private Uri? LoadSnapshot(bool deferred)
    {
        bool lazy = !deferred && _cacheOption != BitmapCacheOption.OnLoad;
        Uri? key = null;
        LazyImageSource source;
        if (_streamSource is { } stream)
        {
            source = LazyImageSource.FromStream(stream, lazy, false);
        }
        else
        {
            key = ResolveAgainstBase(_uriSource!);
            if (TryUseCachedImage(key, deferred))
            {
                return null;
            }

            source = OpenUriSource(key, lazy);
        }

        if (lazy && BeginLazy(source, key))
        {
            return key;
        }

        InstallDecoded(DecodeBytes(source.Take()), deferred);
        return key;
    }

    /// <summary>Takes the decoded data of an image of the same URI from the image cache, as <c>BitmapImage.FinalizeCreation</c> does.</summary>
    /// <param name="uri">The resolved source URI.</param>
    /// <param name="deferred">Whether the data is installed as a deferred snapshot.</param>
    /// <returns>Whether the data came from the cache and no decoding is needed.</returns>
    private bool TryUseCachedImage(Uri uri, bool deferred)
    {
        if ((_createOptions & BitmapCreateOptions.IgnoreImageCache) != 0)
        {
            ImagingCache.RemoveFromImageCache(uri);
            return false;
        }

        if (_cacheOption == BitmapCacheOption.None || ImagingCache.CheckImageCache(uri) is not { } cached || !cached.CheckAccess() || !HasSameDecodeSettings(cached))
        {
            return false;
        }

        if (deferred)
        {
            SetDeferredSnapshot(cached);
        }
        else
        {
            InitializeFrom(cached);
        }

        return true;
    }

    /// <summary>Compares the settings that change the decoded pixels.</summary>
    /// <param name="other">The cached image.</param>
    /// <returns>Whether the cached pixels are the pixels this image would decode.</returns>
    private bool HasSameDecodeSettings(BitmapImage other)
    {
        const BitmapCreateOptions PixelOptions = BitmapCreateOptions.IgnoreColorProfile | BitmapCreateOptions.PreservePixelFormat;
        return other.SourceRect.Equals(SourceRect)
            && other.DecodePixelWidth == DecodePixelWidth
            && other.DecodePixelHeight == DecodePixelHeight
            && other.Rotation == Rotation
            && other._cacheOption != BitmapCacheOption.None
            && (other._createOptions & PixelOptions) == (_createOptions & PixelOptions);
    }

    /// <summary>Puts this image in the image cache when it was decoded from a URI without a failure.</summary>
    /// <param name="uri">The resolved source URI, or null for a stream.</param>
    /// <param name="failed">Whether the decoded data is the placeholder of a failed decode.</param>
    private void InsertInImageCache(Uri? uri, bool failed)
    {
        if (uri is null || failed || _cacheOption == BitmapCacheOption.None)
        {
            return;
        }

        ImagingCache.AddToImageCache(uri, this);
    }
}
