// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland;

/// <summary>Names the notifications that the text input protocol delivers after the compositor applied a pending state.</summary>
internal enum WaylandTextInputEventKind
{
    /// <summary>The preedit text changed, or an empty preedit text removed it.</summary>
    Preedit = 1,

    /// <summary>The input method committed text.</summary>
    Commit = 2,

    /// <summary>The input method asks to delete text around the cursor.</summary>
    DeleteSurroundingText = 3,
}
