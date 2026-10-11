// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace System.Windows.Input;

/// <summary>Identifies a keyboard key.</summary>
[TypeConverter(typeof(KeyConverter))]
[ValueSerializer(typeof(KeyValueSerializer))]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1069", Justification = "Canonical WPF key names include numeric aliases.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "RCS1234", Justification = "Canonical WPF key names include numeric aliases.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2455", Justification = "Canonical WPF key names include numeric aliases.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1720", Justification = "Preserve the canonical WPF Decimal key name.")]
public enum Key
{
    /// <summary>The None key.</summary>
    None = 0,
    /// <summary>The Cancel key.</summary>
    Cancel = 1,
    /// <summary>The Back key.</summary>
    Back = 2,
    /// <summary>The Tab key.</summary>
    Tab = 3,
    /// <summary>The LineFeed key.</summary>
    LineFeed = 4,
    /// <summary>The Clear key.</summary>
    Clear = 5,
    /// <summary>The Return key.</summary>
    Return = 6,
    /// <summary>The Enter key.</summary>
    Enter = 6,
    /// <summary>The Pause key.</summary>
    Pause = 7,
    /// <summary>The Capital key.</summary>
    Capital = 8,
    /// <summary>The CapsLock key.</summary>
    CapsLock = 8,
    /// <summary>The KanaMode key.</summary>
    KanaMode = 9,
    /// <summary>The HangulMode key.</summary>
    HangulMode = 9,
    /// <summary>The JunjaMode key.</summary>
    JunjaMode = 10,
    /// <summary>The FinalMode key.</summary>
    FinalMode = 11,
    /// <summary>The HanjaMode key.</summary>
    HanjaMode = 12,
    /// <summary>The KanjiMode key.</summary>
    KanjiMode = 12,
    /// <summary>The Escape key.</summary>
    Escape = 13,
    /// <summary>The ImeConvert key.</summary>
    ImeConvert = 14,
    /// <summary>The ImeNonConvert key.</summary>
    ImeNonConvert = 15,
    /// <summary>The ImeAccept key.</summary>
    ImeAccept = 16,
    /// <summary>The ImeModeChange key.</summary>
    ImeModeChange = 17,
    /// <summary>The Space key.</summary>
    Space = 18,
    /// <summary>The Prior key.</summary>
    Prior = 19,
    /// <summary>The PageUp key.</summary>
    PageUp = 19,
    /// <summary>The Next key.</summary>
    Next = 20,
    /// <summary>The PageDown key.</summary>
    PageDown = 20,
    /// <summary>The End key.</summary>
    End = 21,
    /// <summary>The Home key.</summary>
    Home = 22,
    /// <summary>The Left key.</summary>
    Left = 23,
    /// <summary>The Up key.</summary>
    Up = 24,
    /// <summary>The Right key.</summary>
    Right = 25,
    /// <summary>The Down key.</summary>
    Down = 26,
    /// <summary>The Select key.</summary>
    Select = 27,
    /// <summary>The Print key.</summary>
    Print = 28,
    /// <summary>The Execute key.</summary>
    Execute = 29,
    /// <summary>The Snapshot key.</summary>
    Snapshot = 30,
    /// <summary>The PrintScreen key.</summary>
    PrintScreen = 30,
    /// <summary>The Insert key.</summary>
    Insert = 31,
    /// <summary>The Delete key.</summary>
    Delete = 32,
    /// <summary>The Help key.</summary>
    Help = 33,
    /// <summary>The D0 key.</summary>
    D0 = 34,
    /// <summary>The D1 key.</summary>
    D1 = 35,
    /// <summary>The D2 key.</summary>
    D2 = 36,
    /// <summary>The D3 key.</summary>
    D3 = 37,
    /// <summary>The D4 key.</summary>
    D4 = 38,
    /// <summary>The D5 key.</summary>
    D5 = 39,
    /// <summary>The D6 key.</summary>
    D6 = 40,
    /// <summary>The D7 key.</summary>
    D7 = 41,
    /// <summary>The D8 key.</summary>
    D8 = 42,
    /// <summary>The D9 key.</summary>
    D9 = 43,
    /// <summary>The A key.</summary>
    A = 44,
    /// <summary>The B key.</summary>
    B = 45,
    /// <summary>The C key.</summary>
    C = 46,
    /// <summary>The D key.</summary>
    D = 47,
    /// <summary>The E key.</summary>
    E = 48,
    /// <summary>The F key.</summary>
    F = 49,
    /// <summary>The G key.</summary>
    G = 50,
    /// <summary>The H key.</summary>
    H = 51,
    /// <summary>The I key.</summary>
    I = 52,
    /// <summary>The J key.</summary>
    J = 53,
    /// <summary>The K key.</summary>
    K = 54,
    /// <summary>The L key.</summary>
    L = 55,
    /// <summary>The M key.</summary>
    M = 56,
    /// <summary>The N key.</summary>
    N = 57,
    /// <summary>The O key.</summary>
    O = 58,
    /// <summary>The P key.</summary>
    P = 59,
    /// <summary>The Q key.</summary>
    Q = 60,
    /// <summary>The R key.</summary>
    R = 61,
    /// <summary>The S key.</summary>
    S = 62,
    /// <summary>The T key.</summary>
    T = 63,
    /// <summary>The U key.</summary>
    U = 64,
    /// <summary>The V key.</summary>
    V = 65,
    /// <summary>The W key.</summary>
    W = 66,
    /// <summary>The X key.</summary>
    X = 67,
    /// <summary>The Y key.</summary>
    Y = 68,
    /// <summary>The Z key.</summary>
    Z = 69,
    /// <summary>The LWin key.</summary>
    LWin = 70,
    /// <summary>The RWin key.</summary>
    RWin = 71,
    /// <summary>The Apps key.</summary>
    Apps = 72,
    /// <summary>The Sleep key.</summary>
    Sleep = 73,
    /// <summary>The NumPad0 key.</summary>
    NumPad0 = 74,
    /// <summary>The NumPad1 key.</summary>
    NumPad1 = 75,
    /// <summary>The NumPad2 key.</summary>
    NumPad2 = 76,
    /// <summary>The NumPad3 key.</summary>
    NumPad3 = 77,
    /// <summary>The NumPad4 key.</summary>
    NumPad4 = 78,
    /// <summary>The NumPad5 key.</summary>
    NumPad5 = 79,
    /// <summary>The NumPad6 key.</summary>
    NumPad6 = 80,
    /// <summary>The NumPad7 key.</summary>
    NumPad7 = 81,
    /// <summary>The NumPad8 key.</summary>
    NumPad8 = 82,
    /// <summary>The NumPad9 key.</summary>
    NumPad9 = 83,
    /// <summary>The Multiply key.</summary>
    Multiply = 84,
    /// <summary>The Add key.</summary>
    Add = 85,
    /// <summary>The Separator key.</summary>
    Separator = 86,
    /// <summary>The Subtract key.</summary>
    Subtract = 87,
    /// <summary>The Decimal key.</summary>
    Decimal = 88,
    /// <summary>The Divide key.</summary>
    Divide = 89,
    /// <summary>The F1 key.</summary>
    F1 = 90,
    /// <summary>The F2 key.</summary>
    F2 = 91,
    /// <summary>The F3 key.</summary>
    F3 = 92,
    /// <summary>The F4 key.</summary>
    F4 = 93,
    /// <summary>The F5 key.</summary>
    F5 = 94,
    /// <summary>The F6 key.</summary>
    F6 = 95,
    /// <summary>The F7 key.</summary>
    F7 = 96,
    /// <summary>The F8 key.</summary>
    F8 = 97,
    /// <summary>The F9 key.</summary>
    F9 = 98,
    /// <summary>The F10 key.</summary>
    F10 = 99,
    /// <summary>The F11 key.</summary>
    F11 = 100,
    /// <summary>The F12 key.</summary>
    F12 = 101,
    /// <summary>The F13 key.</summary>
    F13 = 102,
    /// <summary>The F14 key.</summary>
    F14 = 103,
    /// <summary>The F15 key.</summary>
    F15 = 104,
    /// <summary>The F16 key.</summary>
    F16 = 105,
    /// <summary>The F17 key.</summary>
    F17 = 106,
    /// <summary>The F18 key.</summary>
    F18 = 107,
    /// <summary>The F19 key.</summary>
    F19 = 108,
    /// <summary>The F20 key.</summary>
    F20 = 109,
    /// <summary>The F21 key.</summary>
    F21 = 110,
    /// <summary>The F22 key.</summary>
    F22 = 111,
    /// <summary>The F23 key.</summary>
    F23 = 112,
    /// <summary>The F24 key.</summary>
    F24 = 113,
    /// <summary>The NumLock key.</summary>
    NumLock = 114,
    /// <summary>The Scroll key.</summary>
    Scroll = 115,
    /// <summary>The LeftShift key.</summary>
    LeftShift = 116,
    /// <summary>The RightShift key.</summary>
    RightShift = 117,
    /// <summary>The LeftCtrl key.</summary>
    LeftCtrl = 118,
    /// <summary>The RightCtrl key.</summary>
    RightCtrl = 119,
    /// <summary>The LeftAlt key.</summary>
    LeftAlt = 120,
    /// <summary>The RightAlt key.</summary>
    RightAlt = 121,
    /// <summary>The BrowserBack key.</summary>
    BrowserBack = 122,
    /// <summary>The BrowserForward key.</summary>
    BrowserForward = 123,
    /// <summary>The BrowserRefresh key.</summary>
    BrowserRefresh = 124,
    /// <summary>The BrowserStop key.</summary>
    BrowserStop = 125,
    /// <summary>The BrowserSearch key.</summary>
    BrowserSearch = 126,
    /// <summary>The BrowserFavorites key.</summary>
    BrowserFavorites = 127,
    /// <summary>The BrowserHome key.</summary>
    BrowserHome = 128,
    /// <summary>The VolumeMute key.</summary>
    VolumeMute = 129,
    /// <summary>The VolumeDown key.</summary>
    VolumeDown = 130,
    /// <summary>The VolumeUp key.</summary>
    VolumeUp = 131,
    /// <summary>The MediaNextTrack key.</summary>
    MediaNextTrack = 132,
    /// <summary>The MediaPreviousTrack key.</summary>
    MediaPreviousTrack = 133,
    /// <summary>The MediaStop key.</summary>
    MediaStop = 134,
    /// <summary>The MediaPlayPause key.</summary>
    MediaPlayPause = 135,
    /// <summary>The LaunchMail key.</summary>
    LaunchMail = 136,
    /// <summary>The SelectMedia key.</summary>
    SelectMedia = 137,
    /// <summary>The LaunchApplication1 key.</summary>
    LaunchApplication1 = 138,
    /// <summary>The LaunchApplication2 key.</summary>
    LaunchApplication2 = 139,
    /// <summary>The Oem1 key.</summary>
    Oem1 = 140,
    /// <summary>The OemSemicolon key.</summary>
    OemSemicolon = 140,
    /// <summary>The OemPlus key.</summary>
    OemPlus = 141,
    /// <summary>The OemComma key.</summary>
    OemComma = 142,
    /// <summary>The OemMinus key.</summary>
    OemMinus = 143,
    /// <summary>The OemPeriod key.</summary>
    OemPeriod = 144,
    /// <summary>The Oem2 key.</summary>
    Oem2 = 145,
    /// <summary>The OemQuestion key.</summary>
    OemQuestion = 145,
    /// <summary>The Oem3 key.</summary>
    Oem3 = 146,
    /// <summary>The OemTilde key.</summary>
    OemTilde = 146,
    /// <summary>The AbntC1 key.</summary>
    AbntC1 = 147,
    /// <summary>The AbntC2 key.</summary>
    AbntC2 = 148,
    /// <summary>The Oem4 key.</summary>
    Oem4 = 149,
    /// <summary>The OemOpenBrackets key.</summary>
    OemOpenBrackets = 149,
    /// <summary>The Oem5 key.</summary>
    Oem5 = 150,
    /// <summary>The OemPipe key.</summary>
    OemPipe = 150,
    /// <summary>The Oem6 key.</summary>
    Oem6 = 151,
    /// <summary>The OemCloseBrackets key.</summary>
    OemCloseBrackets = 151,
    /// <summary>The Oem7 key.</summary>
    Oem7 = 152,
    /// <summary>The OemQuotes key.</summary>
    OemQuotes = 152,
    /// <summary>The Oem8 key.</summary>
    Oem8 = 153,
    /// <summary>The Oem102 key.</summary>
    Oem102 = 154,
    /// <summary>The OemBackslash key.</summary>
    OemBackslash = 154,
    /// <summary>The ImeProcessed key.</summary>
    ImeProcessed = 155,
    /// <summary>The System key.</summary>
    System = 156,
    /// <summary>The OemAttn key.</summary>
    OemAttn = 157,
    /// <summary>The DbeAlphanumeric key.</summary>
    DbeAlphanumeric = 157,
    /// <summary>The OemFinish key.</summary>
    OemFinish = 158,
    /// <summary>The DbeKatakana key.</summary>
    DbeKatakana = 158,
    /// <summary>The OemCopy key.</summary>
    OemCopy = 159,
    /// <summary>The DbeHiragana key.</summary>
    DbeHiragana = 159,
    /// <summary>The OemAuto key.</summary>
    OemAuto = 160,
    /// <summary>The DbeSbcsChar key.</summary>
    DbeSbcsChar = 160,
    /// <summary>The OemEnlw key.</summary>
    OemEnlw = 161,
    /// <summary>The DbeDbcsChar key.</summary>
    DbeDbcsChar = 161,
    /// <summary>The OemBackTab key.</summary>
    OemBackTab = 162,
    /// <summary>The DbeRoman key.</summary>
    DbeRoman = 162,
    /// <summary>The Attn key.</summary>
    Attn = 163,
    /// <summary>The DbeNoRoman key.</summary>
    DbeNoRoman = 163,
    /// <summary>The CrSel key.</summary>
    CrSel = 164,
    /// <summary>The DbeEnterWordRegisterMode key.</summary>
    DbeEnterWordRegisterMode = 164,
    /// <summary>The ExSel key.</summary>
    ExSel = 165,
    /// <summary>The DbeEnterImeConfigureMode key.</summary>
    DbeEnterImeConfigureMode = 165,
    /// <summary>The EraseEof key.</summary>
    EraseEof = 166,
    /// <summary>The DbeFlushString key.</summary>
    DbeFlushString = 166,
    /// <summary>The Play key.</summary>
    Play = 167,
    /// <summary>The DbeCodeInput key.</summary>
    DbeCodeInput = 167,
    /// <summary>The Zoom key.</summary>
    Zoom = 168,
    /// <summary>The DbeNoCodeInput key.</summary>
    DbeNoCodeInput = 168,
    /// <summary>The NoName key.</summary>
    NoName = 169,
    /// <summary>The DbeDetermineString key.</summary>
    DbeDetermineString = 169,
    /// <summary>The Pa1 key.</summary>
    Pa1 = 170,
    /// <summary>The DbeEnterDialogConversionMode key.</summary>
    DbeEnterDialogConversionMode = 170,
    /// <summary>The OemClear key.</summary>
    OemClear = 171,
    /// <summary>The DeadCharProcessed key.</summary>
    DeadCharProcessed = 172,
}
