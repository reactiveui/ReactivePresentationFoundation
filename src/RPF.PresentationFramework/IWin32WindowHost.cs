// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Optionally exposes a presentation host's Windows HWND for native dialog ownership.</summary>
/// <remarks>This additive RPF capability is independent of the WPF public API. Hosts without a Windows window need not implement it.</remarks>
public interface IWin32WindowHost : IWindowHost
{
    /// <summary>Gets the current HWND, or zero when no live Windows window is available.</summary>
    /// <remarks>
    /// Read on the host's owning thread. The borrowed handle is valid only while the native window
    /// remains open; callers must not destroy it or retain it beyond the current operation.
    /// WPF-compatible common dialogs capture it before modal callbacks, which may close the owner.
    /// </remarks>
    IntPtr WindowHandle { get; }
}
