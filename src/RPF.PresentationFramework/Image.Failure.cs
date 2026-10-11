// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/Image.cs.
using System.Windows.Media.Imaging;

namespace System.Windows.Controls;

/// <summary>Reports a source that cannot be downloaded or decoded through <see cref="ImageFailed"/>.</summary>
public partial class Image
{
    /// <summary>Stores the subscription to the failure and completion events of the source, or null when the source is not a bitmap.</summary>
    private BitmapSourceListener? _sourceListener;

    /// <summary>Follows a change of the source: the events of the previous bitmap are no longer wanted, and those of the new one are.</summary>
    /// <param name="newSource">The new source.</param>
    private void ObserveSource(ImageSource? newSource)
    {
        _sourceListener?.Detach();
        _sourceListener = null;

        // The events of a frozen bitmap cannot be subscribed to, and a frozen bitmap does not download or decode any more.
        if (newSource is not BitmapSource { IsFrozen: false } bitmap)
        {
            return;
        }

        _sourceListener = new(this, bitmap);
    }

    /// <summary>Reads the size of the source; a source that fails while its size is read is removed and reported.</summary>
    /// <param name="source">The source.</param>
    /// <param name="size">Receives the size, or an empty size when the source failed.</param>
    /// <returns>True when the size was read.</returns>
    private bool TryReadSize(ImageSource source, out Size size)
    {
        try
        {
            size = new(source.Width, source.Height);
            return true;
        }
        catch (Exception failure) when (failure is IOException or FileFormatException or NotSupportedException or InvalidOperationException or ArgumentException)
        {
            RemoveFailedSource(failure);
            size = default;
            return false;
        }
    }

    /// <summary>Removes the source that failed and tells the handlers of <see cref="ImageFailed"/>.</summary>
    /// <param name="failure">The failure.</param>
    private void RemoveFailedSource(Exception failure)
    {
        _sourceListener?.Detach();
        _sourceListener = null;
        SetCurrentValue(SourceProperty, null);
        RaiseEvent(new ExceptionRoutedEventArgs(ImageFailedEvent, failure) { Source = this });
    }

    /// <summary>Follows the failure and completion events of a bitmap without keeping the image alive.</summary>
    private sealed class BitmapSourceListener
    {
        /// <summary>Stores the image that follows the bitmap.</summary>
        private readonly WeakReference<Image> _image;

        /// <summary>Stores the bitmap.</summary>
        private readonly BitmapSource _bitmap;

        /// <summary>Initializes a new instance of the <see cref="BitmapSourceListener"/> class and starts listening.</summary>
        /// <param name="image">The image.</param>
        /// <param name="bitmap">The bitmap.</param>
        internal BitmapSourceListener(Image image, BitmapSource bitmap)
        {
            _image = new(image);
            _bitmap = bitmap;
            bitmap.DownloadCompleted += OnDownloaded;
            bitmap.DownloadFailed += OnFailed;
            bitmap.DecodeFailed += OnFailed;
        }

        /// <summary>Stops listening.</summary>
        internal void Detach()
        {
            // A bitmap that was frozen after the image took it has no subscribers that can be removed.
            if (_bitmap.IsFrozen)
            {
                return;
            }

            _bitmap.DownloadCompleted -= OnDownloaded;
            _bitmap.DownloadFailed -= OnFailed;
            _bitmap.DecodeFailed -= OnFailed;
        }

        /// <summary>Asks the image to measure and draw again when the bitmap has been downloaded.</summary>
        /// <param name="sender">The bitmap.</param>
        /// <param name="e">The event data.</param>
        private void OnDownloaded(object? sender, EventArgs e)
        {
            if (!_image.TryGetTarget(out var image))
            {
                return;
            }

            image.InvalidateMeasure();
            image.InvalidateVisual();
        }

        /// <summary>Removes the bitmap from the image and reports the failure.</summary>
        /// <param name="sender">The bitmap.</param>
        /// <param name="e">The event data.</param>
        private void OnFailed(object? sender, ExceptionEventArgs e)
        {
            if (!_image.TryGetTarget(out var image))
            {
                Detach();
                return;
            }

            image.RemoveFailedSource(e.ErrorException);
        }
    }
}
