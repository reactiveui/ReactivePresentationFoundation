// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>
/// Lets a window host give a native window the source that answers the system gesture queries of the operating system. Windows asks with
/// <c>WM_TABLET_QUERYSYSTEMGESTURESTATUS</c> before it handles a press and hold, a flick or a tap itself. A backend of a system that does not ask does not implement it.
/// </summary>
internal interface INativeSystemGestureBackend
{
    /// <summary>Sets the source that answers the queries for a window.</summary>
    /// <param name="handle">The window identity.</param>
    /// <param name="source">The source, or null to answer with the defaults of the system.</param>
    /// <returns>Zero on success, or a negative status.</returns>
    int SetSystemGestureStatusSource(ulong handle, INativeSystemGestureStatusSource? source);
}
