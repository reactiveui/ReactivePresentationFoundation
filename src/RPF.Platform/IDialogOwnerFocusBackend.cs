// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Optionally reports keyboard focus for default dialog-owner selection.</summary>
internal interface IDialogOwnerFocusBackend
{
    /// <summary>Queries whether a window contains the known keyboard focus.</summary>
    /// <param name="identity">The backend window identity.</param>
    /// <returns>Whether the window contains focus, or null when unknown.</returns>
    bool? HasDialogOwnerFocus(ulong identity);
}
