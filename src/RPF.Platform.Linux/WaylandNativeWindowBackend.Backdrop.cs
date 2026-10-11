// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform.Linux;

/// <summary>Blurs what is behind a window where the compositor offers the KDE blur protocol.</summary>
internal sealed partial class WaylandNativeWindowBackend : INativeWindowBackdropBackend
{
    /// <inheritdoc />
    public bool IsBackdropSupported(WindowBackdropKind kind) => kind == WindowBackdropKind.None || Client().SupportsBlur;

    /// <inheritdoc />
    public bool SetBackdrop(ulong handle, WindowBackdropKind kind) =>
        _windows.TryGetValue(handle, out var window) && window.SetBlur(kind != WindowBackdropKind.None);

    /// <inheritdoc />
    public bool SetImmersiveDarkMode(ulong handle, bool useDarkMode) => false;

    /// <inheritdoc />
    public bool ShowsBehind(ulong handle) => _windows.TryGetValue(handle, out var window) && window.UsesAlpha;
}
