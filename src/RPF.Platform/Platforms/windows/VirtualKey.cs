// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>The Windows virtual-key codes the host recognises, from the Learn virtual-key code table.</summary>
internal enum VirtualKey : uint
{
    /// <summary>The Backspace key (VK_BACK).</summary>
    Back = 0x08,

    /// <summary>The Tab key (VK_TAB).</summary>
    Tab = 0x09,

    /// <summary>The Enter key (VK_RETURN).</summary>
    Return = 0x0D,

    /// <summary>Either Shift key before it is resolved to a side (VK_SHIFT).</summary>
    Shift = 0x10,

    /// <summary>Either Control key before it is resolved to a side (VK_CONTROL).</summary>
    Control = 0x11,

    /// <summary>Either Alt key before it is resolved to a side (VK_MENU).</summary>
    Menu = 0x12,

    /// <summary>The Escape key (VK_ESCAPE).</summary>
    Escape = 0x1B,

    /// <summary>The Space bar (VK_SPACE).</summary>
    Space = 0x20,

    /// <summary>The End key (VK_END).</summary>
    End = 0x23,

    /// <summary>The Home key (VK_HOME).</summary>
    Home = 0x24,

    /// <summary>The Left arrow (VK_LEFT).</summary>
    Left = 0x25,

    /// <summary>The Up arrow (VK_UP).</summary>
    Up = 0x26,

    /// <summary>The Right arrow (VK_RIGHT).</summary>
    Right = 0x27,

    /// <summary>The Down arrow (VK_DOWN).</summary>
    Down = 0x28,

    /// <summary>The Delete key (VK_DELETE).</summary>
    Delete = 0x2E,

    /// <summary>The 0 key; digits run from 0x30 to 0x39.</summary>
    Digit0 = 0x30,

    /// <summary>The 9 key.</summary>
    Digit9 = 0x39,

    /// <summary>The A key; letters run from 0x41 to 0x5A.</summary>
    LetterA = 0x41,

    /// <summary>The Z key.</summary>
    LetterZ = 0x5A,

    /// <summary>The left Windows key (VK_LWIN).</summary>
    LeftWindows = 0x5B,

    /// <summary>The right Windows key (VK_RWIN).</summary>
    RightWindows = 0x5C,

    /// <summary>The numeric keypad 0 key; the ten digit keys run from 0x60 to 0x69 (VK_NUMPAD0 to VK_NUMPAD9).</summary>
    NumPadZero = 0x60,

    /// <summary>The numeric keypad 9 key (VK_NUMPAD9).</summary>
    NumPadNine = 0x69,

    /// <summary>The numeric keypad plus key (VK_ADD).</summary>
    NumPadAdd = 0x6B,

    /// <summary>The numeric keypad decimal key (VK_DECIMAL).</summary>
    NumPadDecimal = 0x6E,

    /// <summary>The left Shift key (VK_LSHIFT).</summary>
    LeftShift = 0xA0,

    /// <summary>The right Shift key (VK_RSHIFT).</summary>
    RightShift = 0xA1,

    /// <summary>The left Control key (VK_LCONTROL).</summary>
    LeftControl = 0xA2,

    /// <summary>The right Control key (VK_RCONTROL).</summary>
    RightControl = 0xA3,

    /// <summary>The left Alt key (VK_LMENU).</summary>
    LeftMenu = 0xA4,

    /// <summary>The right Alt key (VK_RMENU).</summary>
    RightMenu = 0xA5,
}
