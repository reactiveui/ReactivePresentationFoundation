// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.MacOS;

/// <summary>Mac virtual key codes (<c>kVK_*</c>) of the keys the host recognises, taken from Chromium's dom_code_data.inc.</summary>
internal enum MacKeyCode : uint
{
    /// <summary>The A key code.</summary>
    A = 0x00,

    /// <summary>The S key code.</summary>
    S = 0x01,

    /// <summary>The D key code.</summary>
    D = 0x02,

    /// <summary>The F key code.</summary>
    F = 0x03,

    /// <summary>The H key code.</summary>
    H = 0x04,

    /// <summary>The G key code.</summary>
    G = 0x05,

    /// <summary>The Z key code.</summary>
    Z = 0x06,

    /// <summary>The X key code.</summary>
    X = 0x07,

    /// <summary>The C key code.</summary>
    C = 0x08,

    /// <summary>The V key code.</summary>
    V = 0x09,

    /// <summary>The B key code.</summary>
    B = 0x0B,

    /// <summary>The Q key code.</summary>
    Q = 0x0C,

    /// <summary>The W key code.</summary>
    W = 0x0D,

    /// <summary>The E key code.</summary>
    E = 0x0E,

    /// <summary>The R key code.</summary>
    R = 0x0F,

    /// <summary>The Y key code.</summary>
    Y = 0x10,

    /// <summary>The T key code.</summary>
    T = 0x11,

    /// <summary>The Digit1 key code.</summary>
    Digit1 = 0x12,

    /// <summary>The Digit2 key code.</summary>
    Digit2 = 0x13,

    /// <summary>The Digit3 key code.</summary>
    Digit3 = 0x14,

    /// <summary>The Digit4 key code.</summary>
    Digit4 = 0x15,

    /// <summary>The Digit6 key code.</summary>
    Digit6 = 0x16,

    /// <summary>The Digit5 key code.</summary>
    Digit5 = 0x17,

    /// <summary>The Digit9 key code.</summary>
    Digit9 = 0x19,

    /// <summary>The Digit7 key code.</summary>
    Digit7 = 0x1A,

    /// <summary>The Digit8 key code.</summary>
    Digit8 = 0x1C,

    /// <summary>The Digit0 key code.</summary>
    Digit0 = 0x1D,

    /// <summary>The O key code.</summary>
    O = 0x1F,

    /// <summary>The U key code.</summary>
    U = 0x20,

    /// <summary>The I key code.</summary>
    I = 0x22,

    /// <summary>The P key code.</summary>
    P = 0x23,

    /// <summary>The Enter key code.</summary>
    Enter = 0x24,

    /// <summary>The L key code.</summary>
    L = 0x25,

    /// <summary>The J key code.</summary>
    J = 0x26,

    /// <summary>The K key code.</summary>
    K = 0x28,

    /// <summary>The N key code.</summary>
    N = 0x2D,

    /// <summary>The M key code.</summary>
    M = 0x2E,

    /// <summary>The Tab key code.</summary>
    Tab = 0x30,

    /// <summary>The Space key code.</summary>
    Space = 0x31,

    /// <summary>The Backspace key code.</summary>
    Backspace = 0x33,

    /// <summary>The Escape key code.</summary>
    Escape = 0x35,

    /// <summary>The RightSuper key code.</summary>
    RightSuper = 0x36,

    /// <summary>The LeftSuper key code.</summary>
    LeftSuper = 0x37,

    /// <summary>The LeftShift key code.</summary>
    LeftShift = 0x38,

    /// <summary>The LeftAlt key code.</summary>
    LeftAlt = 0x3A,

    /// <summary>The LeftControl key code.</summary>
    LeftControl = 0x3B,

    /// <summary>The RightShift key code.</summary>
    RightShift = 0x3C,

    /// <summary>The RightAlt key code.</summary>
    RightAlt = 0x3D,

    /// <summary>The RightControl key code.</summary>
    RightControl = 0x3E,

    /// <summary>The Home key code.</summary>
    Home = 0x73,

    /// <summary>The Delete key code.</summary>
    Delete = 0x75,

    /// <summary>The End key code.</summary>
    End = 0x77,

    /// <summary>The Left key code.</summary>
    Left = 0x7B,

    /// <summary>The Right key code.</summary>
    Right = 0x7C,

    /// <summary>The Down key code.</summary>
    Down = 0x7D,

    /// <summary>The Up key code.</summary>
    Up = 0x7E,
}
