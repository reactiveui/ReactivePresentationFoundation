// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Provides bitmap download state and notifications.</summary>
public partial class BitmapSource
{
    /// <summary>Download-completion subscriptions.</summary>
    private BitmapEventHandlers<EventHandler> _downloadCompleted = new();

    /// <summary>Download-progress subscriptions.</summary>
    private BitmapEventHandlers<EventHandler<DownloadProgressEventArgs>> _downloadProgress = new();

    /// <summary>Download-failure subscriptions.</summary>
    private BitmapEventHandlers<EventHandler<ExceptionEventArgs>> _downloadFailed = new();

    /// <summary>Decode-failure subscriptions.</summary>
    private BitmapEventHandlers<EventHandler<ExceptionEventArgs>> _decodeFailed = new();

    /// <summary>Occurs when a download completes.</summary>
    public virtual event EventHandler DownloadCompleted
    {
        add
        {
            WritePreamble();
            _downloadCompleted.Add(value);
        }

        remove
        {
            WritePreamble();
            _downloadCompleted.Remove(value);
        }
    }

    /// <summary>Occurs when a download reports progress.</summary>
    public virtual event EventHandler<DownloadProgressEventArgs> DownloadProgress
    {
        add
        {
            WritePreamble();
            _downloadProgress.Add(value);
        }

        remove
        {
            WritePreamble();
            _downloadProgress.Remove(value);
        }
    }

    /// <summary>Occurs when a download fails.</summary>
    public virtual event EventHandler<ExceptionEventArgs> DownloadFailed
    {
        add
        {
            WritePreamble();
            _downloadFailed.Add(value);
        }

        remove
        {
            WritePreamble();
            _downloadFailed.Remove(value);
        }
    }

    /// <summary>Occurs when decoding fails.</summary>
    public virtual event EventHandler<ExceptionEventArgs> DecodeFailed
    {
        add
        {
            WritePreamble();
            _decodeFailed.Add(value);
        }

        remove
        {
            WritePreamble();
            _decodeFailed.Remove(value);
        }
    }

    /// <summary>Gets whether this source is downloading.</summary>
    public virtual bool IsDownloading
    {
        get
        {
            ReadPreamble();
            return false;
        }
    }

    /// <summary>Notifies subscribers that a download completed.</summary>
    internal void RaiseDownloadCompleted()
    {
        foreach (var handler in _downloadCompleted.Snapshot())
        {
            handler(this, null!);
        }
    }

    /// <summary>Notifies subscribers of download progress.</summary>
    /// <param name="args">The progress notification.</param>
    internal void RaiseDownloadProgress(DownloadProgressEventArgs args)
    {
        foreach (var handler in _downloadProgress.Snapshot())
        {
            handler(this, args);
        }
    }

    /// <summary>Notifies subscribers of a download failure.</summary>
    /// <param name="args">The failure notification.</param>
    internal void RaiseDownloadFailed(ExceptionEventArgs args)
    {
        foreach (var handler in _downloadFailed.Snapshot())
        {
            handler(this, args);
        }
    }

    /// <summary>Notifies subscribers of a decode failure.</summary>
    /// <param name="args">The failure notification.</param>
    internal void RaiseDecodeFailed(ExceptionEventArgs args)
    {
        foreach (var handler in _decodeFailed.Snapshot())
        {
            handler(this, args);
        }
    }

    /// <summary>Copies subscriptions when a bitmap source is cloned.</summary>
    /// <param name="source">The source bitmap.</param>
    private void CopyDownloadHandlers(BitmapSource source)
    {
        _downloadCompleted = source._downloadCompleted.Clone();
        _downloadProgress = source._downloadProgress.Clone();
        _downloadFailed = source._downloadFailed.Clone();
        _decodeFailed = source._decodeFailed.Clone();
    }
}
