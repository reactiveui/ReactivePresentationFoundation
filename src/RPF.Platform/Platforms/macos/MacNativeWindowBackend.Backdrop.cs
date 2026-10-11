// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform.MacOS;

/// <summary>Provides the backdrop services of the Cocoa backend.</summary>
internal sealed partial class MacNativeWindowBackend : INativeWindowBackdropBackend
{
    /// <inheritdoc />
    public bool IsBackdropSupported(WindowBackdropKind kind) => true;

    /// <inheritdoc />
    public bool SetBackdrop(ulong handle, WindowBackdropKind kind) => _windows.TryGetValue(handle, out var window) && window.SetBackdrop(kind);

    /// <inheritdoc />
    public bool SetImmersiveDarkMode(ulong handle, bool useDarkMode) => _windows.TryGetValue(handle, out var window) && window.SetImmersiveDarkMode(useDarkMode);

    /// <inheritdoc />
    public bool ShowsBehind(ulong handle) => _windows.TryGetValue(handle, out var window) && window.ShowsBehind;
}
