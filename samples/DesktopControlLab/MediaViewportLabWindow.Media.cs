// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DesktopControlLab;

/// <summary>Invokes real media transports and retains independent session event observations.</summary>
public sealed partial class MediaViewportLabWindow
{
    /// <summary>Opens one local file through two independent genuine media APIs.</summary>
    /// <param name="localPath">The local media file path.</param>
    public void OpenMedia(string localPath)
    {
        BeginMediaCommand();
        try
        {
            if (string.IsNullOrWhiteSpace(localPath))
            {
                throw new ArgumentException("Enter a local file path.", nameof(localPath));
            }

            var uri = new Uri(Path.GetFullPath(localPath), UriKind.Absolute);
            RetireMedia();
            VerifySessionOpen();
            _source.Text = localPath;
            VerifySessionOpen();
            _mediaEvent = $"Open requested: {Path.GetFileName(uri.LocalPath)}";
            _elementEvent = "open requested";
            _playerEvent = "open requested";
            _element.Source = uri;
            VerifySessionOpen();
            _element.Pause();
            VerifySessionOpen();
            _player.Pause();
            VerifySessionOpen();
            _player.Open(uri);
        }
        finally { _mediaCommandActive = false; }
    }

    /// <summary>Requests playback or pause through each independent transport.</summary>
    /// <param name="playing">Whether to request playback.</param>
    public void SetPlayback(bool playing)
    {
        BeginMediaCommand();
        try
        {
            if (_element.LoadedBehavior != MediaState.Manual)
            {
                _mediaEvent = "Select manual behavior to use the transport buttons.";
                return;
            }

            if (playing)
            {
                _element.Play();
                VerifySessionOpen();
                _player.Play();
            }
            else
            {
                _element.Pause();
                VerifySessionOpen();
                _player.Pause();
            }

            VerifySessionOpen();
            _mediaEvent = playing ? "Play requested" : "Pause requested";
        }
        finally { _mediaCommandActive = false; }
    }

    /// <summary>Seeks both sessions to an explicit nonnegative source position.</summary>
    /// <param name="seconds">The source position in seconds.</param>
    public void SeekMedia(double seconds)
    {
        BeginMediaCommand();
        try
        {
            if (!double.IsFinite(seconds) || seconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            if (!_elementOpened || !_playerOpened)
            {
                throw new InvalidOperationException("Wait for MediaOpened on both sessions before seeking.");
            }

            var position = TimeSpan.FromSeconds(seconds);
            _element.Position = position;
            VerifySessionOpen();
            _player.Position = position;
            VerifySessionOpen();
            _mediaEvent = Format($"Seek requested: {seconds:F2} s");
        }
        finally { _mediaCommandActive = false; }
    }

    /// <summary>Closes both sessions and removes their source references.</summary>
    public void CloseMedia()
    {
        BeginMediaCommand(allowClosed: true);
        try { RetireMedia(); }
        finally { _mediaCommandActive = false; }
    }

    /// <summary>Removes or restores the element to exercise its loaded/unloaded policy.</summary>
    /// <param name="detach">Whether to remove the element from its layout slot.</param>
    public void DetachMedia(bool detach)
    {
        VerifySessionOpen();
        _elementSlot.Child = detach ? null : _element;
        VerifySessionOpen();
        if (detach)
        {
            _elementOpened = false;
            _elementEvent = "detached";
        }

        _mediaEvent = detach ? "Element detached; UnloadedBehavior = Close" : "Element reattached; current LoadedBehavior applies";
    }

    /// <summary>Removes or restores the element in its actual layout slot.</summary>
    private void ToggleMediaAttachment() => DetachMedia(_elementSlot.Child is not null);

    /// <summary>Switches the element between manual and loaded playback behavior.</summary>
    private void ToggleLoadedPolicy()
    {
        VerifySessionOpen();
        _element.LoadedBehavior = _element.LoadedBehavior == MediaState.Manual ? MediaState.Play : MediaState.Manual;
        VerifySessionOpen();
        _mediaEvent = $"Element LoadedBehavior = {_element.LoadedBehavior}; UnloadedBehavior = Close";
    }

    /// <summary>Parses the invariant source position and invokes the guarded seek operation.</summary>
    private void ReadSeek()
    {
        if (!double.TryParse(_seek.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds))
        {
            throw new ArgumentException("Seek seconds must be a number using a decimal point.");
        }

        SeekMedia(seconds);
    }

    /// <summary>Records the genuine element opening callback.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The actual event arguments.</param>
    private void ElementOpened(object sender, RoutedEventArgs args)
    {
        _elementOpened = true;
        _elementEvent = "MediaOpened";
    }

    /// <summary>Records the genuine element end callback.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The actual event arguments.</param>
    private void ElementEnded(object sender, RoutedEventArgs args) => _elementEvent = "MediaEnded";

    /// <summary>Records the genuine element failure and disables its metadata reads.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The actual event arguments.</param>
    private void ElementFailed(object? sender, ExceptionRoutedEventArgs args)
    {
        _elementOpened = false;
        _elementEvent = $"MediaFailed: {args.ErrorException.Message}";
    }

    /// <summary>Records the independent player opening callback and invalidates its surface.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The actual event arguments.</param>
    private void PlayerOpened(object? sender, EventArgs args)
    {
        _playerOpened = true;
        _playerEvent = "MediaOpened";
        _playerSurface.InvalidateVisual();
    }

    /// <summary>Records the independent player end callback.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The actual event arguments.</param>
    private void PlayerEnded(object? sender, EventArgs args) => _playerEvent = "MediaEnded";

    /// <summary>Records the independent player failure and disables its metadata reads.</summary>
    /// <param name="sender">The event sender.</param>
    /// <param name="args">The actual event arguments.</param>
    private void PlayerFailed(object? sender, ExceptionEventArgs args)
    {
        _playerOpened = false;
        _playerEvent = $"MediaFailed: {args.ErrorException.Message}";
    }

    /// <summary>Retains genuine video drawing commands without gathering metrics inside rendering.</summary>
    private sealed class PlayerSurface : FrameworkElement
    {
        /// <summary>The divisor that centers the actual scaled video rectangle.</summary>
        private const int CenterDivisor = 2;

        /// <summary>The supplied independent media player drawn by this surface.</summary>
        private readonly MediaPlayer _media;

        /// <summary>Initializes a new instance of the <see cref="PlayerSurface"/> class.</summary>
        /// <param name="media">The independent media player retained by this surface.</param>
        public PlayerSurface(MediaPlayer media)
        {
            _media = media;
            _media.Changed += MediaChanged;
        }

        /// <summary>Removes this surface from the independent player change notifications.</summary>
        public void Detach() => _media.Changed -= MediaChanged;

        /// <inheritdoc/>
        protected override void OnRender(DrawingContext context)
        {
            if (!_media.HasVideo || _media.NaturalVideoWidth == 0 || _media.NaturalVideoHeight == 0 || ActualWidth <= 0 || ActualHeight <= 0)
            {
                return;
            }

            var scale = Math.Min(ActualWidth / _media.NaturalVideoWidth, ActualHeight / _media.NaturalVideoHeight);
            var width = _media.NaturalVideoWidth * scale;
            var height = _media.NaturalVideoHeight * scale;
            context.DrawVideo(
                _media,
                new Rect((ActualWidth - width) / CenterDivisor, (ActualHeight - height) / CenterDivisor, width, height));
        }

        /// <summary>Invalidates retained drawing after a genuine media player change.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The actual event arguments.</param>
        private void MediaChanged(object? sender, EventArgs args) => InvalidateVisual();
    }
}
