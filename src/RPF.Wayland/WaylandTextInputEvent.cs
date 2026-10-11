// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Wayland;

/// <summary>Describes one notification from the input method, with text positions counted in UTF-16 code units.</summary>
/// <param name="Kind">The kind of notification.</param>
/// <param name="Text">The preedit or committed text, which is empty for a deletion.</param>
/// <param name="Caret">The caret index in the preedit text, or -1 when the compositor hides the cursor.</param>
/// <param name="DeleteBefore">The number of code units to delete before the cursor.</param>
/// <param name="DeleteAfter">The number of code units to delete after the cursor.</param>
internal readonly record struct WaylandTextInputEvent(WaylandTextInputEventKind Kind, string Text, int Caret, int DeleteBefore, int DeleteAfter);
