// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Wayland;

/// <summary>Linux input event key codes (<c>KEY_*</c> in linux/input-event-codes.h) that the host recognises.</summary>
internal enum LinuxKey : uint
{
    /// <summary>The KEY_ESC key code.</summary>
    Escape = 1,

    /// <summary>The KEY_1 key code.</summary>
    Digit1 = 2,

    /// <summary>The KEY_2 key code.</summary>
    Digit2 = 3,

    /// <summary>The KEY_3 key code.</summary>
    Digit3 = 4,

    /// <summary>The KEY_4 key code.</summary>
    Digit4 = 5,

    /// <summary>The KEY_5 key code.</summary>
    Digit5 = 6,

    /// <summary>The KEY_6 key code.</summary>
    Digit6 = 7,

    /// <summary>The KEY_7 key code.</summary>
    Digit7 = 8,

    /// <summary>The KEY_8 key code.</summary>
    Digit8 = 9,

    /// <summary>The KEY_9 key code.</summary>
    Digit9 = 10,

    /// <summary>The KEY_0 key code.</summary>
    Digit0 = 11,

    /// <summary>The KEY_BACKSPACE key code.</summary>
    Backspace = 14,

    /// <summary>The KEY_TAB key code.</summary>
    Tab = 15,

    /// <summary>The KEY_Q key code.</summary>
    Q = 16,

    /// <summary>The KEY_W key code.</summary>
    W = 17,

    /// <summary>The KEY_E key code.</summary>
    E = 18,

    /// <summary>The KEY_R key code.</summary>
    R = 19,

    /// <summary>The KEY_T key code.</summary>
    T = 20,

    /// <summary>The KEY_Y key code.</summary>
    Y = 21,

    /// <summary>The KEY_U key code.</summary>
    U = 22,

    /// <summary>The KEY_I key code.</summary>
    I = 23,

    /// <summary>The KEY_O key code.</summary>
    O = 24,

    /// <summary>The KEY_P key code.</summary>
    P = 25,

    /// <summary>The KEY_ENTER key code.</summary>
    Enter = 28,

    /// <summary>The KEY_LEFTCTRL key code.</summary>
    LeftControl = 29,

    /// <summary>The KEY_A key code.</summary>
    A = 30,

    /// <summary>The KEY_S key code.</summary>
    S = 31,

    /// <summary>The KEY_D key code.</summary>
    D = 32,

    /// <summary>The KEY_F key code.</summary>
    F = 33,

    /// <summary>The KEY_G key code.</summary>
    G = 34,

    /// <summary>The KEY_H key code.</summary>
    H = 35,

    /// <summary>The KEY_J key code.</summary>
    J = 36,

    /// <summary>The KEY_K key code.</summary>
    K = 37,

    /// <summary>The KEY_L key code.</summary>
    L = 38,

    /// <summary>The KEY_LEFTSHIFT key code.</summary>
    LeftShift = 42,

    /// <summary>The KEY_Z key code.</summary>
    Z = 44,

    /// <summary>The KEY_X key code.</summary>
    X = 45,

    /// <summary>The KEY_C key code.</summary>
    C = 46,

    /// <summary>The KEY_V key code.</summary>
    V = 47,

    /// <summary>The KEY_B key code.</summary>
    B = 48,

    /// <summary>The KEY_N key code.</summary>
    N = 49,

    /// <summary>The KEY_M key code.</summary>
    M = 50,

    /// <summary>The KEY_RIGHTSHIFT key code.</summary>
    RightShift = 54,

    /// <summary>The KEY_LEFTALT key code.</summary>
    LeftAlt = 56,

    /// <summary>The KEY_SPACE key code.</summary>
    Space = 57,

    /// <summary>The KEY_KP7 key code.</summary>
    KeypadSeven = 71,

    /// <summary>The KEY_KP8 key code.</summary>
    KeypadEight = 72,

    /// <summary>The KEY_KP9 key code.</summary>
    KeypadNine = 73,

    /// <summary>The KEY_KP4 key code.</summary>
    KeypadFour = 75,

    /// <summary>The KEY_KP5 key code.</summary>
    KeypadFive = 76,

    /// <summary>The KEY_KP6 key code.</summary>
    KeypadSix = 77,

    /// <summary>The KEY_KPPLUS key code.</summary>
    KeypadPlus = 78,

    /// <summary>The KEY_KP1 key code.</summary>
    KeypadOne = 79,

    /// <summary>The KEY_KP2 key code.</summary>
    KeypadTwo = 80,

    /// <summary>The KEY_KP3 key code.</summary>
    KeypadThree = 81,

    /// <summary>The KEY_KP0 key code.</summary>
    KeypadZero = 82,

    /// <summary>The KEY_KPDOT key code.</summary>
    KeypadDot = 83,

    /// <summary>The KEY_RIGHTCTRL key code.</summary>
    RightControl = 97,

    /// <summary>The KEY_RIGHTALT key code.</summary>
    RightAlt = 100,

    /// <summary>The KEY_HOME key code.</summary>
    Home = 102,

    /// <summary>The KEY_UP key code.</summary>
    Up = 103,

    /// <summary>The KEY_LEFT key code.</summary>
    Left = 105,

    /// <summary>The KEY_RIGHT key code.</summary>
    Right = 106,

    /// <summary>The KEY_END key code.</summary>
    End = 107,

    /// <summary>The KEY_DOWN key code.</summary>
    Down = 108,

    /// <summary>The KEY_DELETE key code.</summary>
    Delete = 111,

    /// <summary>The KEY_LEFTMETA key code.</summary>
    LeftMeta = 125,

    /// <summary>The KEY_RIGHTMETA key code.</summary>
    RightMeta = 126,
}
