// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland;

/// <summary>Translates Linux input event key and button codes into the host's portable codes.</summary>
/// <remarks>
/// Linux codes come from linux/input-event-codes.h. Wayland sends them unchanged in wl_keyboard.key and wl_pointer.button,
/// so the host key reports the physical key position independent of the active layout.
/// </remarks>
internal static class KeyMap
{
    /// <summary>The host modifier bit for Alt.</summary>
    internal const uint AltFlag = 1;

    /// <summary>The host modifier bit for Control.</summary>
    internal const uint ControlFlag = 2;

    /// <summary>The host modifier bit for Shift.</summary>
    internal const uint ShiftFlag = 4;

    /// <summary>The host modifier bit for the Windows or Super key.</summary>
    internal const uint SuperFlag = 8;

    /// <summary>The Linux code of the left mouse button (BTN_LEFT).</summary>
    private const uint ButtonLeft = 0x110;

    /// <summary>The Linux code of the right mouse button (BTN_RIGHT).</summary>
    private const uint ButtonRight = 0x111;

    /// <summary>The Linux code of the middle mouse button (BTN_MIDDLE).</summary>
    private const uint ButtonMiddle = 0x112;

    /// <summary>The Linux code of the first extra mouse button (BTN_SIDE).</summary>
    private const uint ButtonSide = 0x113;

    /// <summary>The Linux code of the second extra mouse button (BTN_EXTRA).</summary>
    private const uint ButtonExtra = 0x114;

    /// <summary>The host button identity for the left button.</summary>
    private const uint HostLeft = 1;

    /// <summary>The host button identity for the right button.</summary>
    private const uint HostRight = 2;

    /// <summary>The host button identity for the middle button.</summary>
    private const uint HostMiddle = 3;

    /// <summary>The host button identity for the first extra button.</summary>
    private const uint HostExtraOne = 4;

    /// <summary>The host button identity for the second extra button.</summary>
    private const uint HostExtraTwo = 5;

    /// <summary>Gets the host key code for a Linux key code.</summary>
    /// <param name="evdevCode">The Linux key code.</param>
    /// <returns>The host key code, or zero when the key has no portable identity.</returns>
    internal static uint HostKeyCode(uint evdevCode) => (uint)MapKey((LinuxKey)evdevCode);

    /// <summary>Gets the host modifier bit a Linux key code sets while held.</summary>
    /// <param name="evdevCode">The Linux key code.</param>
    /// <returns>The modifier bit, or zero for other keys.</returns>
    internal static uint ModifierFlag(uint evdevCode) => (LinuxKey)evdevCode switch
    {
        LinuxKey.LeftShift or LinuxKey.RightShift => ShiftFlag,
        LinuxKey.LeftControl or LinuxKey.RightControl => ControlFlag,
        LinuxKey.LeftAlt or LinuxKey.RightAlt => AltFlag,
        LinuxKey.LeftMeta or LinuxKey.RightMeta => SuperFlag,
        _ => 0,
    };

    /// <summary>Gets the host button identity for a Linux button code.</summary>
    /// <param name="evdevButton">The Linux button code.</param>
    /// <returns>One for left, two for right, three for middle, four and five for the extra buttons, otherwise zero.</returns>
    internal static uint HostButton(uint evdevButton) => evdevButton switch
    {
        ButtonLeft => HostLeft,
        ButtonRight => HostRight,
        ButtonMiddle => HostMiddle,
        ButtonSide => HostExtraOne,
        ButtonExtra => HostExtraTwo,
        _ => 0,
    };

    /// <summary>Maps a Linux key to the host key.</summary>
    /// <param name="key">The Linux key.</param>
    /// <returns>The host key, or <see cref="HostKey.None"/>.</returns>
    private static HostKey MapKey(LinuxKey key) => key switch
    {
        LinuxKey.Backspace => HostKey.Backspace,
        LinuxKey.Tab => HostKey.Tab,
        LinuxKey.Enter => HostKey.Enter,
        LinuxKey.Escape => HostKey.Escape,
        LinuxKey.Space => HostKey.Space,
        LinuxKey.Delete => HostKey.Delete,
        LinuxKey.Left => HostKey.Left,
        LinuxKey.Right => HostKey.Right,
        LinuxKey.Up => HostKey.Up,
        LinuxKey.Down => HostKey.Down,
        LinuxKey.Home => HostKey.Home,
        LinuxKey.End => HostKey.End,
        LinuxKey.A => HostKey.A,
        LinuxKey.B => HostKey.B,
        LinuxKey.C => HostKey.C,
        LinuxKey.D => HostKey.D,
        LinuxKey.E => HostKey.E,
        LinuxKey.F => HostKey.F,
        LinuxKey.G => HostKey.G,
        LinuxKey.H => HostKey.H,
        LinuxKey.I => HostKey.I,
        LinuxKey.J => HostKey.J,
        LinuxKey.K => HostKey.K,
        LinuxKey.L => HostKey.L,
        LinuxKey.M => HostKey.M,
        LinuxKey.N => HostKey.N,
        LinuxKey.O => HostKey.O,
        LinuxKey.P => HostKey.P,
        LinuxKey.Q => HostKey.Q,
        LinuxKey.R => HostKey.R,
        LinuxKey.S => HostKey.S,
        LinuxKey.T => HostKey.T,
        LinuxKey.U => HostKey.U,
        LinuxKey.V => HostKey.V,
        LinuxKey.W => HostKey.W,
        LinuxKey.X => HostKey.X,
        LinuxKey.Y => HostKey.Y,
        LinuxKey.Z => HostKey.Z,
        LinuxKey.Digit0 => HostKey.Digit0,
        LinuxKey.Digit1 => HostKey.Digit1,
        LinuxKey.Digit2 => HostKey.Digit2,
        LinuxKey.Digit3 => HostKey.Digit3,
        LinuxKey.Digit4 => HostKey.Digit4,
        LinuxKey.Digit5 => HostKey.Digit5,
        LinuxKey.Digit6 => HostKey.Digit6,
        LinuxKey.Digit7 => HostKey.Digit7,
        LinuxKey.Digit8 => HostKey.Digit8,
        LinuxKey.Digit9 => HostKey.Digit9,
        LinuxKey.LeftShift => HostKey.LeftShift,
        LinuxKey.RightShift => HostKey.RightShift,
        LinuxKey.LeftControl => HostKey.LeftControl,
        LinuxKey.RightControl => HostKey.RightControl,
        LinuxKey.LeftAlt => HostKey.LeftAlt,
        LinuxKey.RightAlt => HostKey.RightAlt,
        LinuxKey.LeftMeta => HostKey.LeftSuper,
        LinuxKey.RightMeta => HostKey.RightSuper,
        _ => MapKeypad(key),
    };

    /// <summary>Maps a key of the numeric keypad to the host key.</summary>
    /// <param name="key">The Linux key.</param>
    /// <returns>The host key, or <see cref="HostKey.None"/>.</returns>
    private static HostKey MapKeypad(LinuxKey key) => key switch
    {
        LinuxKey.KeypadZero => HostKey.NumPad0,
        LinuxKey.KeypadOne => HostKey.NumPad1,
        LinuxKey.KeypadTwo => HostKey.NumPad2,
        LinuxKey.KeypadThree => HostKey.NumPad3,
        LinuxKey.KeypadFour => HostKey.NumPad4,
        LinuxKey.KeypadFive => HostKey.NumPad5,
        LinuxKey.KeypadSix => HostKey.NumPad6,
        LinuxKey.KeypadSeven => HostKey.NumPad7,
        LinuxKey.KeypadEight => HostKey.NumPad8,
        LinuxKey.KeypadNine => HostKey.NumPad9,
        LinuxKey.KeypadPlus => HostKey.NumPadAdd,
        LinuxKey.KeypadDot => HostKey.NumPadDecimal,
        _ => HostKey.None,
    };
}
