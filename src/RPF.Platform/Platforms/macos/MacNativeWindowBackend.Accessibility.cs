// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Serves the automation peer tree of a window to VoiceOver.</summary>
internal sealed partial class MacNativeWindowBackend : INativeAccessibilityBackend
{
    /// <inheritdoc />
    public IDisposable? AttachAccessibility(ulong handle, Window window) =>
        _windows.TryGetValue(handle, out var native) ? native.AttachAccessibility(window) : null;
}
