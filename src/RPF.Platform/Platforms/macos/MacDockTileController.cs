// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using AppKit;
using CoreGraphics;
using Foundation;

namespace RPF.Platform.MacOS;

/// <summary>Owns what is shown on the dock tile of the application, which all windows share: the content view with the progress bar and the overlay, and the request for attention.</summary>
internal sealed partial class MacDockTileController : IDisposable
{
    /// <summary>The side of the content view when the dock tile does not report its size yet.</summary>
    private const double FallbackSize = 128;

    /// <summary>The view that draws the icon, the overlay and the bar, created when it is first needed.</summary>
    private MacDockTileView? _view;

    /// <summary>The timer that moves the stripes of an indeterminate bar, or null while none is shown.</summary>
    private NSTimer? _timer;

    /// <summary>The identifier that <c>requestUserAttention:</c> returned for the request that is open.</summary>
    private nint _attentionRequest;

    /// <summary>Whether a request for attention is open.</summary>
    private bool _attentionOpen;

    /// <inheritdoc />
    public void Dispose()
    {
        SetAnimated(false);
        SetAttention(false);
        ClearView(NSApplication.SharedApplication.DockTile);
        _view?.Dispose();
        _view = null;
    }

    /// <summary>Applies the badge of the tile.</summary>
    /// <param name="text">The text of the badge, or null to remove it.</param>
    internal static void SetBadge(string? text) => NSApplication.SharedApplication.DockTile.BadgeLabel = text ?? string.Empty;

    /// <summary>Applies a progress bar to the tile. A bar that asks for attention bounces the dock icon until the application is active; the request is withdrawn when the bar changes.</summary>
    /// <param name="progress">The bar; hidden removes it.</param>
    internal void SetProgress(in MacDockProgress progress)
    {
        var view = ViewFor(progress.Visible || _view?.Overlay is not null);
        if (view is not null)
        {
            view.Progress = progress;
        }

        SetAttention(progress.RequestsAttention);
        SetAnimated(progress.Visible && progress.Striped);
        Refresh();
    }

    /// <summary>Applies the overlay icon to the tile.</summary>
    /// <param name="overlay">The image, or null to remove it.</param>
    internal void SetOverlay(NSImage? overlay)
    {
        var view = ViewFor(overlay is not null || _view?.Progress.Visible == true);
        if (view is not null)
        {
            view.Overlay = overlay;
        }

        Refresh();
    }

    /// <summary>Restores the application icon. The managed ContentView setter rejects AppKit’s nil value.</summary>
    /// <param name="tile">The application dock tile.</param>
    private static void ClearView(NSDockTile tile)
    {
        if (tile.ContentView is not null)
        {
            NativeMethods.SetContentView(tile.Handle, ObjCRuntime.Selector.GetHandle("setContentView:"), 0);
        }
    }

    /// <summary>Creates the content view when something is to be drawn.</summary>
    /// <param name="needed">Whether the view is needed.</param>
    /// <returns>The view, or the existing one, or null when it is not needed and was never created.</returns>
    private MacDockTileView? ViewFor(bool needed)
    {
        if (_view is not null || !needed)
        {
            return _view;
        }

        var size = NSApplication.SharedApplication.DockTile.Size;
        var side = size.Width > 0 && size.Height > 0 ? Math.Min(size.Width, size.Height) : FallbackSize;
        _view = new(new CGRect(0, 0, side, side));
        return _view;
    }

    /// <summary>Gives the tile the view while something is drawn, and the plain icon of the application otherwise, then draws it.</summary>
    private void Refresh()
    {
        var tile = NSApplication.SharedApplication.DockTile;
        var drawn = _view is not null && (_view.Progress.Visible || _view.Overlay is not null);
        if (_view is not null)
        {
            _view.NeedsDisplay = true;
        }

        if (drawn)
        {
            tile.ContentView = _view!;
        }
        else
        {
            ClearView(tile);
        }

        tile.Display();
    }

    /// <summary>Opens or withdraws the request for the attention of the user.</summary>
    /// <param name="wanted">Whether a request is wanted.</param>
    private void SetAttention(bool wanted)
    {
        if (wanted == _attentionOpen)
        {
            return;
        }

        var application = NSApplication.SharedApplication;
        if (wanted)
        {
            _attentionRequest = application.RequestUserAttention(NSRequestUserAttentionType.CriticalRequest);
        }
        else
        {
            application.CancelUserAttentionRequest(_attentionRequest);
        }

        _attentionOpen = wanted;
    }

    /// <summary>Starts or stops the timer that redraws the stripes.</summary>
    /// <param name="animated">Whether the stripes move.</param>
    private void SetAnimated(bool animated)
    {
        if (animated == (_timer is not null))
        {
            return;
        }

        if (animated)
        {
            _timer = NSTimer.CreateRepeatingScheduledTimer(MacStripes.FrameInterval, _ => Refresh());
            return;
        }

        _timer?.Invalidate();
        _timer?.Dispose();
        _timer = null;
    }

    /// <summary>AppKit property setters with nullable native arguments.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Assigns the dock tile view, accepting nil to restore the default icon.</summary>
        /// <param name="receiver">The dock tile.</param>
        /// <param name="selector">The content view setter.</param>
        /// <param name="view">The native view or nil.</param>
        [LibraryImport("/usr/lib/libobjc.A.dylib", EntryPoint = "objc_msgSend")]
        internal static partial void SetContentView(nint receiver, nint selector, nint view);
    }
}
