// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Weakly forwards download notifications along a bitmap source chain.</summary>
internal sealed class BitmapDownloadLink
{
    /// <summary>The bitmap receiving forwarded notifications.</summary>
    private readonly WeakReference<BitmapSource> _target;

    /// <summary>Rebuilds the receiving bitmap after download completion.</summary>
    private readonly Action<BitmapSource> _completed;

    /// <summary>The source to which this link is attached.</summary>
    private BitmapSource? _source;

    /// <summary>The completion delegate reused when detaching.</summary>
    private EventHandler? _onCompleted;

    /// <summary>The progress delegate reused when detaching.</summary>
    private EventHandler<DownloadProgressEventArgs>? _onProgress;

    /// <summary>The error delegate reused when detaching.</summary>
    private EventHandler<ExceptionEventArgs>? _onFailed;

    /// <summary>Initializes a new instance of the <see cref="BitmapDownloadLink"/> class.</summary>
    /// <param name="target">The receiving bitmap.</param>
    /// <param name="completed">The static completion callback.</param>
    internal BitmapDownloadLink(BitmapSource target, Action<BitmapSource> completed)
    {
        _target = new(target);
        _completed = completed;
    }

    /// <summary>Changes the source of notifications.</summary>
    /// <param name="source">The new source.</param>
    internal void SetSource(BitmapSource? source)
    {
        if (ReferenceEquals(_source, source))
        {
            return;
        }

        Detach();
        if (source?.IsFrozen != false)
        {
            return;
        }

        _source = source;
        source.DownloadCompleted += _onCompleted ??= OnCompleted;
        source.DownloadProgress += _onProgress ??= OnProgress;
        source.DownloadFailed += _onFailed ??= OnFailed;
    }

    /// <summary>Removes handlers from the current source.</summary>
    private void Detach()
    {
        var source = _source;
        _source = null;
        if (source?.IsFrozen != false)
        {
            return;
        }

        source.DownloadCompleted -= _onCompleted;
        source.DownloadProgress -= _onProgress;
        source.DownloadFailed -= _onFailed;
    }

    /// <summary>Rebuilds the target once and forwards completion.</summary>
    /// <param name="sender">The sending source.</param>
    /// <param name="args">The completion arguments.</param>
    private void OnCompleted(object? sender, EventArgs args)
    {
        if (!ReferenceEquals(sender, _source))
        {
            return;
        }

        Detach();
        if (!_target.TryGetTarget(out var target))
        {
            return;
        }

        _completed(target);
    }

    /// <summary>Forwards a download progress notification.</summary>
    /// <param name="sender">The sending source.</param>
    /// <param name="args">The progress arguments.</param>
    private void OnProgress(object? sender, DownloadProgressEventArgs args)
    {
        if (!ReferenceEquals(sender, _source))
        {
            return;
        }

        if (_target.TryGetTarget(out var target))
        {
            target.RaiseDownloadProgress(args);
            return;
        }

        Detach();
    }

    /// <summary>Forwards a terminal download failure once.</summary>
    /// <param name="sender">The sending source.</param>
    /// <param name="args">The failure arguments.</param>
    private void OnFailed(object? sender, ExceptionEventArgs args)
    {
        if (!ReferenceEquals(sender, _source))
        {
            return;
        }

        Detach();
        if (!_target.TryGetTarget(out var target))
        {
            return;
        }

        target.RaiseDownloadFailed(args);
    }
}
