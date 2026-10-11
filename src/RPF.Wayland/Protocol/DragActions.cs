// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Protocol;

/// <summary>The drag-and-drop actions of the wl_data_device_manager protocol, which are masks of the actions a source allows.</summary>
internal static class DragActions
{
    /// <summary>No action.</summary>
    internal const uint None = 0;

    /// <summary>The data is copied.</summary>
    internal const uint Copy = 1;

    /// <summary>The data is moved.</summary>
    internal const uint Move = 2;

    /// <summary>The destination asks the user which action to take.</summary>
    internal const uint Ask = 4;
}
