// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Wpf.Skia;

/// <summary>Bounds copied Skia images to one current copy per weak viewport source.</summary>
internal sealed class ViewportImageCache : IDisposable
{
    /// <summary>Stores source for the retained viewport.</summary>
    private readonly WeakReference<ViewportSceneSource> _source;

    /// <summary>Stores identity for the retained viewport.</summary>
    private object? _identity;

    /// <summary>The target request revision that owns the current copied image.</summary>
    private ulong _requestTargetRevision;

    /// <summary>Stores image for the retained viewport.</summary>
    private SKImage? _image;

    /// <summary>Initializes a new instance of the <see cref="ViewportImageCache"/> class.</summary>
    /// <param name="source">The source.</param>
    private ViewportImageCache(ViewportSceneSource source)
    {
        _source = new(source);
    }

    /// <summary>Finalizes an instance of the <see cref="ViewportImageCache"/> class.</summary>
    ~ViewportImageCache() => Clear();

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_source.TryGetTarget(out var source))
        {
            source.TargetRetired -= OnTargetRetired;
        }

        Clear();
        GC.SuppressFinalize(this);
    }

    /// <summary>Observes typed retirement only after the cache has finished construction.</summary>
    /// <param name="source">The source owned by the current dispatcher.</param>
    /// <returns>The initialized copied-image cache.</returns>
    internal static ViewportImageCache Create(ViewportSceneSource source)
    {
        var cache = new ViewportImageCache(source);
        source.TargetRetired += cache.OnTargetRetired;
        return cache;
    }

    /// <summary>Returns the current copied frame and disposes its prior copy on replacement.</summary>
    /// <param name="frame">The independently retained pixels, which may precede the current request.</param>
    /// <param name="requestTargetRevision">The actual render request revision captured before provider acquisition.</param>
    /// <returns>The renderer-owned image.</returns>
    internal SKImage GetImage(IViewportFrameLease frame, ulong requestTargetRevision)
    {
        if (_image is not null && ReferenceEquals(_identity, frame.CacheIdentity))
        {
            _requestTargetRevision = Math.Max(_requestTargetRevision, requestTargetRevision);
            return _image;
        }

        using var colorSpace = SKColorSpace.CreateSrgb();
        var info = new SKImageInfo(frame.PixelWidth, frame.PixelHeight, SKColorType.Bgra8888, SKAlphaType.Premul, colorSpace);
        var candidate = SKImage.FromPixelCopy(info, frame.PixelAddress, frame.RowBytes)
            ?? throw new InvalidOperationException("The retained native viewport image could not be copied into Skia.");
        var old = _image;
        _image = candidate;
        _identity = frame.CacheIdentity;
        _requestTargetRevision = requestTargetRevision;
        old?.Dispose();
        return candidate;
    }

    /// <summary>Disposes the current copied image after actual source target retirement.</summary>
    /// <param name="sender">The retiring source.</param>
    /// <param name="args">The retired target identity.</param>
    private void OnTargetRetired(object? sender, ViewportSceneSource.TargetRetiredEventArgs args)
    {
        if (_requestTargetRevision > args.TargetRevision)
        {
            return;
        }

        Clear();
    }

    /// <summary>Disposes the retained copied image and clears its cache identity.</summary>
    private void Clear()
    {
        _image?.Dispose();
        _image = null;
        _identity = null;
        _requestTargetRevision = 0;
    }
}
