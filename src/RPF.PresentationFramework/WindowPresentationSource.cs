// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows;

/// <summary>Presents a window's visual tree through the native host that shows the window.</summary>
internal sealed class WindowPresentationSource : PresentationSource, IDisposable
{
    /// <summary>Renders the window through its composition target.</summary>
    private readonly WindowCompositionTarget _compositionTarget = new();

    /// <summary>Initializes a new instance of the <see cref="WindowPresentationSource"/> class and registers it.</summary>
    /// <param name="window">The window that is the root of this source.</param>
    internal WindowPresentationSource(Window window)
    {
        AddSource();
        RootVisual = window;
        _compositionTarget.RootVisual = window;
    }

    /// <summary>Disposes the composition target and unregisters this source.</summary>
    public void Dispose()
    {
        _compositionTarget.Dispose();
        RemoveSource();
    }

    /// <inheritdoc/>
    internal override Point GetScreenOrigin() => RootVisual is Window window ? ReadScreenOrigin(window) : default;

    /// <inheritdoc/>
    internal override bool SetCursor(Cursor cursor) =>
        RootVisual is Window { NativeHost: RPF.Presentation.ICursorWindowHost host } && host.SetCursor(cursor.GetCursorType(), cursor.GetData());

    /// <inheritdoc/>
    protected override CompositionTarget GetCompositionTargetCore() => _compositionTarget;

    /// <summary>Reads where the client area of a window or of the window of an open popup is on the screen.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The screen position, or the origin when the host does not report one.</returns>
    private static Point ReadScreenOrigin(Window window)
    {
        if (window.NativeHost is not RPF.Presentation.IPopupWindowHost host)
        {
            return default;
        }

        var ownerRelative = host.CoordinateSpace == RPF.Presentation.PopupCoordinateSpace.OwnerClient;
        if (!RPF.Presentation.PopupPresentationRuntime.TryGetPopupBounds(window, out var bounds) || bounds.IsEmpty)
        {
            return ownerRelative ? default : host.ClientOrigin;
        }

        var owner = ownerRelative && window.Owner is { } parent ? ReadScreenOrigin(parent) : default;
        return new(owner.X + bounds.X, owner.Y + bounds.Y);
    }
}
