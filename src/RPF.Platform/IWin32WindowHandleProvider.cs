// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Optionally translates opaque backend window identities to borrowed Windows HWNDs.</summary>
internal interface IWin32WindowHandleProvider
{
    /// <summary>Reads the current HWND without creating or retaining a window.</summary>
    /// <param name="handle">The backend window identity.</param>
    /// <returns>The live HWND, or zero when the identity has no open Windows window.</returns>
    IntPtr GetWindowHandle(ulong handle);
}
