// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optionally assigns the Win32 owner of an existing backend window.</summary>
internal interface IWin32WindowOwnerBackend
{
    /// <summary>Sets or clears the owner of a window.</summary>
    /// <param name="identity">The opaque backend window identity.</param>
    /// <param name="owner">The owner HWND, or zero to clear the owner.</param>
    /// <returns>Zero on success, or a negative status when the window is unavailable or the native call fails.</returns>
    int SetOwner(ulong identity, nint owner);
}
