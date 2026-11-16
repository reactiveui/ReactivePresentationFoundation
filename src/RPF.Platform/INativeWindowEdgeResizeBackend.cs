// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform;

/// <summary>Optional native support for starting an operating system resize of a window from one of its edges or corners.</summary>
internal interface INativeWindowEdgeResizeBackend
{
    /// <summary>Starts a resize that follows the pointer press in progress.</summary>
    /// <param name="handle">The native window identity.</param>
    /// <param name="direction">The edge or corner the user grabbed.</param>
    /// <returns>Whether the resize began.</returns>
    bool BeginResize(ulong handle, ResizeGripDirection direction);
}
