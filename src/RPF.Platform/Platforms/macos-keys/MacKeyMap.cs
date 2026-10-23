// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Input;

namespace RPF.Platform.MacOS;

/// <summary>Translates Mac virtual key codes into the host's portable key codes.</summary>
internal static class MacKeyMap
{
    /// <summary>Maps a Mac key code to a host key.</summary>
    /// <param name="keyCode">The key code from NSEvent.keyCode.</param>
    /// <returns>The host key, or <see cref="HostKey.None"/> when the key has no portable identity.</returns>
    internal static HostKey Map(ushort keyCode) => (MacKeyCode)keyCode switch
    {
        MacKeyCode.A => HostKey.A,
        MacKeyCode.S => HostKey.S,
        MacKeyCode.D => HostKey.D,
        MacKeyCode.F => HostKey.F,
        MacKeyCode.H => HostKey.H,
        MacKeyCode.G => HostKey.G,
        MacKeyCode.Z => HostKey.Z,
        MacKeyCode.X => HostKey.X,
        MacKeyCode.C => HostKey.C,
        MacKeyCode.V => HostKey.V,
        MacKeyCode.B => HostKey.B,
        MacKeyCode.Q => HostKey.Q,
        MacKeyCode.W => HostKey.W,
        MacKeyCode.E => HostKey.E,
        MacKeyCode.R => HostKey.R,
        MacKeyCode.Y => HostKey.Y,
        MacKeyCode.T => HostKey.T,
        MacKeyCode.Digit1 => HostKey.Digit1,
        MacKeyCode.Digit2 => HostKey.Digit2,
        MacKeyCode.Digit3 => HostKey.Digit3,
        MacKeyCode.Digit4 => HostKey.Digit4,
        MacKeyCode.Digit6 => HostKey.Digit6,
        MacKeyCode.Digit5 => HostKey.Digit5,
        MacKeyCode.Digit9 => HostKey.Digit9,
        MacKeyCode.Digit7 => HostKey.Digit7,
        MacKeyCode.Digit8 => HostKey.Digit8,
        MacKeyCode.Digit0 => HostKey.Digit0,
        MacKeyCode.O => HostKey.O,
        MacKeyCode.U => HostKey.U,
        MacKeyCode.I => HostKey.I,
        MacKeyCode.P => HostKey.P,
        MacKeyCode.Enter => HostKey.Enter,
        MacKeyCode.L => HostKey.L,
        MacKeyCode.J => HostKey.J,
        MacKeyCode.K => HostKey.K,
        MacKeyCode.N => HostKey.N,
        MacKeyCode.M => HostKey.M,
        MacKeyCode.Tab => HostKey.Tab,
        MacKeyCode.Space => HostKey.Space,
        MacKeyCode.Backspace => HostKey.Backspace,
        MacKeyCode.Escape => HostKey.Escape,
        MacKeyCode.RightSuper => HostKey.RightSuper,
        MacKeyCode.LeftSuper => HostKey.LeftSuper,
        MacKeyCode.LeftShift => HostKey.LeftShift,
        MacKeyCode.LeftAlt => HostKey.LeftAlt,
        MacKeyCode.LeftControl => HostKey.LeftControl,
        MacKeyCode.RightShift => HostKey.RightShift,
        MacKeyCode.RightAlt => HostKey.RightAlt,
        MacKeyCode.RightControl => HostKey.RightControl,
        MacKeyCode.Home => HostKey.Home,
        MacKeyCode.Delete => HostKey.Delete,
        MacKeyCode.End => HostKey.End,
        MacKeyCode.Left => HostKey.Left,
        MacKeyCode.Right => HostKey.Right,
        MacKeyCode.Down => HostKey.Down,
        MacKeyCode.Up => HostKey.Up,
        _ => HostKey.None,
    };
}
