// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Wayland.Protocol;

namespace RPF.Wayland;

/// <summary>Negotiates the decorations of the toplevel and fixes its size.</summary>
internal sealed partial class WaylandWindow
{
    /// <summary>Gets the decoration mode the compositor announced last, or zero when it announced none or offers no decoration protocol.</summary>
    internal uint DecorationMode => _decoration?.Mode ?? 0;

    /// <summary>Changes what the window asks of the compositor. The transparency of the frames cannot change.</summary>
    /// <param name="chrome">The new chrome.</param>
    internal void SetChrome(WaylandWindowChrome chrome)
    {
        if (_toplevel is null || !IsOpen)
        {
            return;
        }

        var decorationChanged = chrome.Decorated != _chrome.Decorated;
        _chrome = chrome with { Transparent = _chrome.Transparent };
        _negotiatesDecoration = true;
        if (decorationChanged)
        {
            if (_decoration is null)
            {
                CreateDecoration();
            }
            else
            {
                _decoration.SetMode(chrome.Decorated ? ZxdgToplevelDecorationV1.ServerSide : ZxdgToplevelDecorationV1.ClientSide);
            }
        }

        ApplyFixedSize();
        _client.Connection.Flush();
    }

    /// <summary>Asks the compositor for the decorations of the window, which must happen before the first commit of the toplevel.</summary>
    private void CreateDecoration()
    {
        if (!_negotiatesDecoration || _toplevel is null || _decoration is not null || _client.GetDecorationManager() is not { } manager)
        {
            return;
        }

        _decoration = manager.GetToplevelDecoration(_toplevel);
        _decoration.SetMode(_chrome.Decorated ? ZxdgToplevelDecorationV1.ServerSide : ZxdgToplevelDecorationV1.ClientSide);
    }

    /// <summary>Makes the window as large as its current size at most and at least when the user cannot resize it, and restores the limits otherwise.</summary>
    private void ApplyFixedSize()
    {
        if (_toplevel is null || !IsOpen)
        {
            return;
        }

        if (_chrome.FixedSize)
        {
            _toplevel.SetMinSize(Width, Height);
            _toplevel.SetMaxSize(Width, Height);
            _surface.Commit();
            _wasFixed = true;
            return;
        }

        if (!_wasFixed)
        {
            return;
        }

        _sizeConstraints.Resend(_toplevel, _surface);
        _wasFixed = false;
    }
}
