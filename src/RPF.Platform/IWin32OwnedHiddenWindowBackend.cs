// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optionally creates a hidden Win32 window with an owner already assigned.</summary>
internal interface IWin32OwnedHiddenWindowBackend
{
    /// <summary>Creates a hidden window with its owner supplied during native creation.</summary>
    /// <param name="title">The UTF-8 window title.</param>
    /// <param name="width">The client width.</param>
    /// <param name="height">The client height.</param>
    /// <param name="owner">The owner HWND, or zero.</param>
    /// <returns>The opaque backend window identity.</returns>
    ulong CreateHiddenOwned(ReadOnlySpan<byte> title, uint width, uint height, nint owner);
}
