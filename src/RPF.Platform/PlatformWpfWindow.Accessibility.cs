// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Hands the automation peer tree of the window to the screen readers of the platform.</summary>
public sealed partial class PlatformWpfWindow
{
    /// <summary>Stops serving the peer tree of the window, or null when it is not served.</summary>
    private IDisposable? _accessibility;

    /// <summary>Lets the platform serve the peer tree of the window to its screen readers, when the backend can.</summary>
    private void RegisterAccessibility()
    {
        if (_handle == 0 || _accessibility is not null || _backend is not INativeAccessibilityBackend backend)
        {
            return;
        }

        _accessibility = backend.AttachAccessibility(_handle, _window);
    }

    /// <summary>Stops the platform from serving the peer tree of the window.</summary>
    private void UnregisterAccessibility()
    {
        var accessibility = _accessibility;
        _accessibility = null;
        accessibility?.Dispose();
    }
}
