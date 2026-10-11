// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland.Interop;

/// <summary>The libxkbcommon object types a handle can own.</summary>
internal enum XkbKind
{
    /// <summary>A context (xkb_context).</summary>
    Context,

    /// <summary>A compiled keymap (xkb_keymap).</summary>
    Keymap,

    /// <summary>Per-keyboard state (xkb_state).</summary>
    State,
}
