// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Serves the automation peer tree of the window to VoiceOver.</summary>
internal sealed partial class MacWindow
{
    /// <summary>The bridge that serves the peer tree, or null while none is attached.</summary>
    private MacAccessibilityBridge? _accessibility;

    /// <summary>Starts serving the peer tree of a window through the content view. The tree itself is built when AppKit first asks for it.</summary>
    /// <param name="served">The window whose peer tree is served.</param>
    /// <returns>The bridge, to dispose when the window stops being served, or null when the window has no content view.</returns>
    internal IDisposable? AttachAccessibility(Window served)
    {
        if (_view is not { } view)
        {
            return null;
        }

        _accessibility?.Dispose();
        _accessibility = MacAccessibilityBridge.Create(view, _window, served);
        return _accessibility;
    }

    /// <summary>Stops serving the peer tree.</summary>
    private void DetachAccessibility()
    {
        _accessibility?.Dispose();
        _accessibility = null;
    }
}
