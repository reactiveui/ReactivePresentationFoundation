// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>Translates Windows key messages into the host's portable key codes and modifier flags.</summary>
internal static class WindowsKeyMap
{
    /// <summary>The host modifier bit for Alt.</summary>
    internal const uint AltFlag = 1;

    /// <summary>The host modifier bit for Control.</summary>
    internal const uint ControlFlag = 2;

    /// <summary>The host modifier bit for Shift.</summary>
    internal const uint ShiftFlag = 4;

    /// <summary>The host modifier bit for the Windows key.</summary>
    internal const uint SuperFlag = 8;

    /// <summary>The bit position of the scan code in a key message's longParameter.</summary>
    private const int ScanCodeShift = 16;

    /// <summary>The mask of the scan code byte after shifting.</summary>
    private const uint ScanCodeMask = 0xFF;

    /// <summary>The bit position of the extended-key flag in a key message's longParameter.</summary>
    private const int ExtendedShift = 24;

    /// <summary>The bit of GetKeyState's result that is set while a key is down.</summary>
    private const short DownBit = unchecked((short)0x8000);

    /// <summary>The scan-code prefix that marks an extended key.</summary>
    private const uint ExtendedPrefix = 0xE000;

    /// <summary>Maps a key message to a host key.</summary>
    /// <param name="virtualKey">The virtual-key code from wordParameter.</param>
    /// <param name="longParameter">The key message's longParameter, holding the scan code and extended flag.</param>
    /// <returns>The host key, or <see cref="HostKey.None"/>.</returns>
    internal static HostKey Map(nuint virtualKey, nint longParameter)
    {
        var key = ResolveSide((uint)virtualKey, longParameter);
        return MapResolved((VirtualKey)key);
    }

    /// <summary>Reads the held modifiers from the keyboard state.</summary>
    /// <returns>The host modifier flags.</returns>
    internal static uint CurrentModifiers()
    {
        var flags = 0U;
        flags |= IsDown(Win32.VkMenu) ? AltFlag : 0;
        flags |= IsDown(Win32.VkControl) ? ControlFlag : 0;
        flags |= IsDown(Win32.VkShift) ? ShiftFlag : 0;
        flags |= IsDown(Win32.VkLeftWindows) || IsDown(Win32.VkRightWindows) ? SuperFlag : 0;
        return flags;
    }

    /// <summary>Resolves the generic Shift, Control and Alt codes to their left or right variants.</summary>
    /// <param name="virtualKey">The virtual-key code.</param>
    /// <param name="longParameter">The key message's longParameter.</param>
    /// <returns>The resolved virtual-key code.</returns>
    private static uint ResolveSide(uint virtualKey, nint longParameter)
    {
        var generic = (VirtualKey)virtualKey is VirtualKey.Shift or VirtualKey.Control or VirtualKey.Menu;
        if (!generic)
        {
            return virtualKey;
        }

        var flags = unchecked((uint)longParameter);
        var scan = (flags >> ScanCodeShift) & ScanCodeMask;
        var extended = ((flags >> ExtendedShift) & 1) != 0;
        var code = extended ? scan | ExtendedPrefix : scan;
        var resolved = UnsafeNativeMethods.MapVirtualKey(code, Win32.MapScanCodeToVirtualKeyEx);
        return resolved != 0 ? resolved : virtualKey;
    }

    /// <summary>Maps a resolved virtual key to a host key.</summary>
    /// <param name="key">The virtual key.</param>
    /// <returns>The host key.</returns>
    private static HostKey MapResolved(VirtualKey key) => key switch
    {
        VirtualKey.Back => HostKey.Backspace,
        VirtualKey.Tab => HostKey.Tab,
        VirtualKey.Return => HostKey.Enter,
        VirtualKey.Escape => HostKey.Escape,
        VirtualKey.Space => HostKey.Space,
        VirtualKey.Delete => HostKey.Delete,
        VirtualKey.Left => HostKey.Left,
        VirtualKey.Right => HostKey.Right,
        VirtualKey.Up => HostKey.Up,
        VirtualKey.Down => HostKey.Down,
        VirtualKey.Home => HostKey.Home,
        VirtualKey.End => HostKey.End,
        VirtualKey.LeftShift => HostKey.LeftShift,
        VirtualKey.RightShift => HostKey.RightShift,
        VirtualKey.LeftControl => HostKey.LeftControl,
        VirtualKey.RightControl => HostKey.RightControl,
        VirtualKey.LeftMenu => HostKey.LeftAlt,
        VirtualKey.RightMenu => HostKey.RightAlt,
        VirtualKey.LeftWindows => HostKey.LeftSuper,
        VirtualKey.RightWindows => HostKey.RightSuper,
        >= VirtualKey.LetterA and <= VirtualKey.LetterZ => HostKey.A + (key - VirtualKey.LetterA),
        >= VirtualKey.Digit0 and <= VirtualKey.Digit9 => HostKey.Digit0 + (key - VirtualKey.Digit0),
        >= VirtualKey.NumPadZero and <= VirtualKey.NumPadNine => HostKey.NumPad0 + (key - VirtualKey.NumPadZero),
        VirtualKey.NumPadAdd => HostKey.NumPadAdd,
        VirtualKey.NumPadDecimal => HostKey.NumPadDecimal,
        _ => HostKey.None,
    };

    /// <summary>Checks whether a key is down.</summary>
    /// <param name="virtualKey">The virtual-key code.</param>
    /// <returns>Whether the key is down.</returns>
    private static bool IsDown(int virtualKey) => (UnsafeNativeMethods.GetKeyState(virtualKey) & DownBit) != 0;
}
