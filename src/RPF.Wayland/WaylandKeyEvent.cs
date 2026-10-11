// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland;

/// <summary>Describes one key event of the seat as the window receives it, with the keysym and the modifier mask that an input method reads.</summary>
/// <param name="EvdevCode">The Linux key code.</param>
/// <param name="Pressed">Whether the key went down.</param>
/// <param name="Modifiers">The host modifier flags of <see cref="KeyMap"/> while the key changed.</param>
/// <param name="Scalar">The Unicode scalar that a press produces, or zero.</param>
/// <param name="DeadAccent">The spacing accent of a dead key press, or zero.</param>
/// <param name="KeySym">The keysym of the key in the current layout and modifier state.</param>
/// <param name="ModifierMask">The XKB modifier mask before the key changed: depressed, latched and locked modifiers, whose low byte has the X11 modifier bits.</param>
internal readonly record struct WaylandKeyEvent(uint EvdevCode, bool Pressed, uint Modifiers, uint Scalar, char DeadAccent, uint KeySym, uint ModifierMask);
