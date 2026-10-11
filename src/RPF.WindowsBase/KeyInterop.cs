// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf, licensed to the .NET Foundation under the MIT license.

namespace System.Windows.Input;

/// <summary>Converts between Win32 virtual-key codes and <see cref="Key"/> values.</summary>
public static class KeyInterop
{
    /// <summary>Converts a Win32 virtual-key code to a key.</summary>
    /// <param name="virtualKey">The Win32 virtual-key code.</param>
    /// <returns>The corresponding key, or <see cref="Key.None"/> for an unmapped code.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Maintainability",
        "SST1523",
        Justification = "Keeps the canonical WPF virtual-key mapping in one auditable table; partitioning obscures parity and the generic modifier aliases.")]
    public static Key KeyFromVirtualKey(int virtualKey) => virtualKey switch
    {
        (int)VirtualKey.Cancel => Key.Cancel,
        (int)VirtualKey.Back => Key.Back,
        (int)VirtualKey.Tab => Key.Tab,
        (int)VirtualKey.Clear => Key.Clear,
        (int)VirtualKey.Return => Key.Return,
        (int)VirtualKey.Pause => Key.Pause,
        (int)VirtualKey.Capital => Key.Capital,
        (int)VirtualKey.Kana => Key.KanaMode,
        (int)VirtualKey.Junja => Key.JunjaMode,
        (int)VirtualKey.Final => Key.FinalMode,
        (int)VirtualKey.Kanji => Key.KanjiMode,
        (int)VirtualKey.Escape => Key.Escape,
        (int)VirtualKey.Convert => Key.ImeConvert,
        (int)VirtualKey.Nonconvert => Key.ImeNonConvert,
        (int)VirtualKey.Accept => Key.ImeAccept,
        (int)VirtualKey.Modechange => Key.ImeModeChange,
        (int)VirtualKey.Space => Key.Space,
        (int)VirtualKey.Prior => Key.Prior,
        (int)VirtualKey.Next => Key.Next,
        (int)VirtualKey.End => Key.End,
        (int)VirtualKey.Home => Key.Home,
        (int)VirtualKey.Left => Key.Left,
        (int)VirtualKey.Up => Key.Up,
        (int)VirtualKey.Right => Key.Right,
        (int)VirtualKey.Down => Key.Down,
        (int)VirtualKey.Select => Key.Select,
        (int)VirtualKey.Print => Key.Print,
        (int)VirtualKey.Execute => Key.Execute,
        (int)VirtualKey.Snapshot => Key.Snapshot,
        (int)VirtualKey.Insert => Key.Insert,
        (int)VirtualKey.Delete => Key.Delete,
        (int)VirtualKey.Help => Key.Help,
        (int)VirtualKey.D0 => Key.D0,
        (int)VirtualKey.D1 => Key.D1,
        (int)VirtualKey.D2 => Key.D2,
        (int)VirtualKey.D3 => Key.D3,
        (int)VirtualKey.D4 => Key.D4,
        (int)VirtualKey.D5 => Key.D5,
        (int)VirtualKey.D6 => Key.D6,
        (int)VirtualKey.D7 => Key.D7,
        (int)VirtualKey.D8 => Key.D8,
        (int)VirtualKey.D9 => Key.D9,
        (int)VirtualKey.A => Key.A,
        (int)VirtualKey.B => Key.B,
        (int)VirtualKey.C => Key.C,
        (int)VirtualKey.D => Key.D,
        (int)VirtualKey.E => Key.E,
        (int)VirtualKey.F => Key.F,
        (int)VirtualKey.G => Key.G,
        (int)VirtualKey.H => Key.H,
        (int)VirtualKey.I => Key.I,
        (int)VirtualKey.J => Key.J,
        (int)VirtualKey.K => Key.K,
        (int)VirtualKey.L => Key.L,
        (int)VirtualKey.M => Key.M,
        (int)VirtualKey.N => Key.N,
        (int)VirtualKey.O => Key.O,
        (int)VirtualKey.P => Key.P,
        (int)VirtualKey.Q => Key.Q,
        (int)VirtualKey.R => Key.R,
        (int)VirtualKey.S => Key.S,
        (int)VirtualKey.T => Key.T,
        (int)VirtualKey.U => Key.U,
        (int)VirtualKey.V => Key.V,
        (int)VirtualKey.W => Key.W,
        (int)VirtualKey.X => Key.X,
        (int)VirtualKey.Y => Key.Y,
        (int)VirtualKey.Z => Key.Z,
        (int)VirtualKey.Lwin => Key.LWin,
        (int)VirtualKey.Rwin => Key.RWin,
        (int)VirtualKey.Apps => Key.Apps,
        (int)VirtualKey.Sleep => Key.Sleep,
        (int)VirtualKey.Numpad0 => Key.NumPad0,
        (int)VirtualKey.Numpad1 => Key.NumPad1,
        (int)VirtualKey.Numpad2 => Key.NumPad2,
        (int)VirtualKey.Numpad3 => Key.NumPad3,
        (int)VirtualKey.Numpad4 => Key.NumPad4,
        (int)VirtualKey.Numpad5 => Key.NumPad5,
        (int)VirtualKey.Numpad6 => Key.NumPad6,
        (int)VirtualKey.Numpad7 => Key.NumPad7,
        (int)VirtualKey.Numpad8 => Key.NumPad8,
        (int)VirtualKey.Numpad9 => Key.NumPad9,
        (int)VirtualKey.Multiply => Key.Multiply,
        (int)VirtualKey.Add => Key.Add,
        (int)VirtualKey.Separator => Key.Separator,
        (int)VirtualKey.Subtract => Key.Subtract,
        (int)VirtualKey.Decimal => Key.Decimal,
        (int)VirtualKey.Divide => Key.Divide,
        (int)VirtualKey.F1 => Key.F1,
        (int)VirtualKey.F2 => Key.F2,
        (int)VirtualKey.F3 => Key.F3,
        (int)VirtualKey.F4 => Key.F4,
        (int)VirtualKey.F5 => Key.F5,
        (int)VirtualKey.F6 => Key.F6,
        (int)VirtualKey.F7 => Key.F7,
        (int)VirtualKey.F8 => Key.F8,
        (int)VirtualKey.F9 => Key.F9,
        (int)VirtualKey.F10 => Key.F10,
        (int)VirtualKey.F11 => Key.F11,
        (int)VirtualKey.F12 => Key.F12,
        (int)VirtualKey.F13 => Key.F13,
        (int)VirtualKey.F14 => Key.F14,
        (int)VirtualKey.F15 => Key.F15,
        (int)VirtualKey.F16 => Key.F16,
        (int)VirtualKey.F17 => Key.F17,
        (int)VirtualKey.F18 => Key.F18,
        (int)VirtualKey.F19 => Key.F19,
        (int)VirtualKey.F20 => Key.F20,
        (int)VirtualKey.F21 => Key.F21,
        (int)VirtualKey.F22 => Key.F22,
        (int)VirtualKey.F23 => Key.F23,
        (int)VirtualKey.F24 => Key.F24,
        (int)VirtualKey.Numlock => Key.NumLock,
        (int)VirtualKey.Scroll => Key.Scroll,
        (int)VirtualKey.Shift or (int)VirtualKey.Lshift => Key.LeftShift,
        (int)VirtualKey.Rshift => Key.RightShift,
        (int)VirtualKey.Control or (int)VirtualKey.Lcontrol => Key.LeftCtrl,
        (int)VirtualKey.Rcontrol => Key.RightCtrl,
        (int)VirtualKey.Menu or (int)VirtualKey.Lmenu => Key.LeftAlt,
        (int)VirtualKey.Rmenu => Key.RightAlt,
        (int)VirtualKey.BrowserBack => Key.BrowserBack,
        (int)VirtualKey.BrowserForward => Key.BrowserForward,
        (int)VirtualKey.BrowserRefresh => Key.BrowserRefresh,
        (int)VirtualKey.BrowserStop => Key.BrowserStop,
        (int)VirtualKey.BrowserSearch => Key.BrowserSearch,
        (int)VirtualKey.BrowserFavorites => Key.BrowserFavorites,
        (int)VirtualKey.BrowserHome => Key.BrowserHome,
        (int)VirtualKey.VolumeMute => Key.VolumeMute,
        (int)VirtualKey.VolumeDown => Key.VolumeDown,
        (int)VirtualKey.VolumeUp => Key.VolumeUp,
        (int)VirtualKey.MediaNextTrack => Key.MediaNextTrack,
        (int)VirtualKey.MediaPrevTrack => Key.MediaPreviousTrack,
        (int)VirtualKey.MediaStop => Key.MediaStop,
        (int)VirtualKey.MediaPlayPause => Key.MediaPlayPause,
        (int)VirtualKey.LaunchMail => Key.LaunchMail,
        (int)VirtualKey.LaunchMediaSelect => Key.SelectMedia,
        (int)VirtualKey.LaunchApp1 => Key.LaunchApplication1,
        (int)VirtualKey.LaunchApp2 => Key.LaunchApplication2,
        (int)VirtualKey.Oem1 => Key.OemSemicolon,
        (int)VirtualKey.OemPlus => Key.OemPlus,
        (int)VirtualKey.OemComma => Key.OemComma,
        (int)VirtualKey.OemMinus => Key.OemMinus,
        (int)VirtualKey.OemPeriod => Key.OemPeriod,
        (int)VirtualKey.Oem2 => Key.OemQuestion,
        (int)VirtualKey.Oem3 => Key.OemTilde,
        (int)VirtualKey.C1 => Key.AbntC1,
        (int)VirtualKey.C2 => Key.AbntC2,
        (int)VirtualKey.Oem4 => Key.OemOpenBrackets,
        (int)VirtualKey.Oem5 => Key.OemPipe,
        (int)VirtualKey.Oem6 => Key.OemCloseBrackets,
        (int)VirtualKey.Oem7 => Key.OemQuotes,
        (int)VirtualKey.Oem8 => Key.Oem8,
        (int)VirtualKey.Oem102 => Key.OemBackslash,
        (int)VirtualKey.Processkey => Key.ImeProcessed,
        (int)VirtualKey.OemAttn => Key.OemAttn,
        (int)VirtualKey.OemFinish => Key.OemFinish,
        (int)VirtualKey.OemCopy => Key.OemCopy,
        (int)VirtualKey.OemAuto => Key.OemAuto,
        (int)VirtualKey.OemEnlw => Key.OemEnlw,
        (int)VirtualKey.OemBacktab => Key.OemBackTab,
        (int)VirtualKey.Attn => Key.Attn,
        (int)VirtualKey.Crsel => Key.CrSel,
        (int)VirtualKey.Exsel => Key.ExSel,
        (int)VirtualKey.Ereof => Key.EraseEof,
        (int)VirtualKey.Play => Key.Play,
        (int)VirtualKey.Zoom => Key.Zoom,
        (int)VirtualKey.Noname => Key.NoName,
        (int)VirtualKey.Pa1 => Key.Pa1,
        (int)VirtualKey.OemClear => Key.OemClear,
        _ => Key.None,
    };

    /// <summary>Converts a key to a Win32 virtual-key code.</summary>
    /// <param name="key">The key to convert.</param>
    /// <returns>The corresponding virtual-key code, or zero for an unmapped key.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Maintainability",
        "SST1523",
        Justification = "Keeps the canonical WPF reverse virtual-key mapping in one auditable table alongside the forward mapping for parity maintenance.")]
    public static int VirtualKeyFromKey(Key key) => key switch
    {
        Key.Cancel => (int)VirtualKey.Cancel,
        Key.Back => (int)VirtualKey.Back,
        Key.Tab => (int)VirtualKey.Tab,
        Key.Clear => (int)VirtualKey.Clear,
        Key.Return => (int)VirtualKey.Return,
        Key.Pause => (int)VirtualKey.Pause,
        Key.Capital => (int)VirtualKey.Capital,
        Key.KanaMode => (int)VirtualKey.Kana,
        Key.JunjaMode => (int)VirtualKey.Junja,
        Key.FinalMode => (int)VirtualKey.Final,
        Key.KanjiMode => (int)VirtualKey.Kanji,
        Key.Escape => (int)VirtualKey.Escape,
        Key.ImeConvert => (int)VirtualKey.Convert,
        Key.ImeNonConvert => (int)VirtualKey.Nonconvert,
        Key.ImeAccept => (int)VirtualKey.Accept,
        Key.ImeModeChange => (int)VirtualKey.Modechange,
        Key.Space => (int)VirtualKey.Space,
        Key.Prior => (int)VirtualKey.Prior,
        Key.Next => (int)VirtualKey.Next,
        Key.End => (int)VirtualKey.End,
        Key.Home => (int)VirtualKey.Home,
        Key.Left => (int)VirtualKey.Left,
        Key.Up => (int)VirtualKey.Up,
        Key.Right => (int)VirtualKey.Right,
        Key.Down => (int)VirtualKey.Down,
        Key.Select => (int)VirtualKey.Select,
        Key.Print => (int)VirtualKey.Print,
        Key.Execute => (int)VirtualKey.Execute,
        Key.Snapshot => (int)VirtualKey.Snapshot,
        Key.Insert => (int)VirtualKey.Insert,
        Key.Delete => (int)VirtualKey.Delete,
        Key.Help => (int)VirtualKey.Help,
        Key.D0 => (int)VirtualKey.D0,
        Key.D1 => (int)VirtualKey.D1,
        Key.D2 => (int)VirtualKey.D2,
        Key.D3 => (int)VirtualKey.D3,
        Key.D4 => (int)VirtualKey.D4,
        Key.D5 => (int)VirtualKey.D5,
        Key.D6 => (int)VirtualKey.D6,
        Key.D7 => (int)VirtualKey.D7,
        Key.D8 => (int)VirtualKey.D8,
        Key.D9 => (int)VirtualKey.D9,
        Key.A => (int)VirtualKey.A,
        Key.B => (int)VirtualKey.B,
        Key.C => (int)VirtualKey.C,
        Key.D => (int)VirtualKey.D,
        Key.E => (int)VirtualKey.E,
        Key.F => (int)VirtualKey.F,
        Key.G => (int)VirtualKey.G,
        Key.H => (int)VirtualKey.H,
        Key.I => (int)VirtualKey.I,
        Key.J => (int)VirtualKey.J,
        Key.K => (int)VirtualKey.K,
        Key.L => (int)VirtualKey.L,
        Key.M => (int)VirtualKey.M,
        Key.N => (int)VirtualKey.N,
        Key.O => (int)VirtualKey.O,
        Key.P => (int)VirtualKey.P,
        Key.Q => (int)VirtualKey.Q,
        Key.R => (int)VirtualKey.R,
        Key.S => (int)VirtualKey.S,
        Key.T => (int)VirtualKey.T,
        Key.U => (int)VirtualKey.U,
        Key.V => (int)VirtualKey.V,
        Key.W => (int)VirtualKey.W,
        Key.X => (int)VirtualKey.X,
        Key.Y => (int)VirtualKey.Y,
        Key.Z => (int)VirtualKey.Z,
        Key.LWin => (int)VirtualKey.Lwin,
        Key.RWin => (int)VirtualKey.Rwin,
        Key.Apps => (int)VirtualKey.Apps,
        Key.Sleep => (int)VirtualKey.Sleep,
        Key.NumPad0 => (int)VirtualKey.Numpad0,
        Key.NumPad1 => (int)VirtualKey.Numpad1,
        Key.NumPad2 => (int)VirtualKey.Numpad2,
        Key.NumPad3 => (int)VirtualKey.Numpad3,
        Key.NumPad4 => (int)VirtualKey.Numpad4,
        Key.NumPad5 => (int)VirtualKey.Numpad5,
        Key.NumPad6 => (int)VirtualKey.Numpad6,
        Key.NumPad7 => (int)VirtualKey.Numpad7,
        Key.NumPad8 => (int)VirtualKey.Numpad8,
        Key.NumPad9 => (int)VirtualKey.Numpad9,
        Key.Multiply => (int)VirtualKey.Multiply,
        Key.Add => (int)VirtualKey.Add,
        Key.Separator => (int)VirtualKey.Separator,
        Key.Subtract => (int)VirtualKey.Subtract,
        Key.Decimal => (int)VirtualKey.Decimal,
        Key.Divide => (int)VirtualKey.Divide,
        Key.F1 => (int)VirtualKey.F1,
        Key.F2 => (int)VirtualKey.F2,
        Key.F3 => (int)VirtualKey.F3,
        Key.F4 => (int)VirtualKey.F4,
        Key.F5 => (int)VirtualKey.F5,
        Key.F6 => (int)VirtualKey.F6,
        Key.F7 => (int)VirtualKey.F7,
        Key.F8 => (int)VirtualKey.F8,
        Key.F9 => (int)VirtualKey.F9,
        Key.F10 => (int)VirtualKey.F10,
        Key.F11 => (int)VirtualKey.F11,
        Key.F12 => (int)VirtualKey.F12,
        Key.F13 => (int)VirtualKey.F13,
        Key.F14 => (int)VirtualKey.F14,
        Key.F15 => (int)VirtualKey.F15,
        Key.F16 => (int)VirtualKey.F16,
        Key.F17 => (int)VirtualKey.F17,
        Key.F18 => (int)VirtualKey.F18,
        Key.F19 => (int)VirtualKey.F19,
        Key.F20 => (int)VirtualKey.F20,
        Key.F21 => (int)VirtualKey.F21,
        Key.F22 => (int)VirtualKey.F22,
        Key.F23 => (int)VirtualKey.F23,
        Key.F24 => (int)VirtualKey.F24,
        Key.NumLock => (int)VirtualKey.Numlock,
        Key.Scroll => (int)VirtualKey.Scroll,
        Key.LeftShift => (int)VirtualKey.Lshift,
        Key.RightShift => (int)VirtualKey.Rshift,
        Key.LeftCtrl => (int)VirtualKey.Lcontrol,
        Key.RightCtrl => (int)VirtualKey.Rcontrol,
        Key.LeftAlt => (int)VirtualKey.Lmenu,
        Key.RightAlt => (int)VirtualKey.Rmenu,
        Key.BrowserBack => (int)VirtualKey.BrowserBack,
        Key.BrowserForward => (int)VirtualKey.BrowserForward,
        Key.BrowserRefresh => (int)VirtualKey.BrowserRefresh,
        Key.BrowserStop => (int)VirtualKey.BrowserStop,
        Key.BrowserSearch => (int)VirtualKey.BrowserSearch,
        Key.BrowserFavorites => (int)VirtualKey.BrowserFavorites,
        Key.BrowserHome => (int)VirtualKey.BrowserHome,
        Key.VolumeMute => (int)VirtualKey.VolumeMute,
        Key.VolumeDown => (int)VirtualKey.VolumeDown,
        Key.VolumeUp => (int)VirtualKey.VolumeUp,
        Key.MediaNextTrack => (int)VirtualKey.MediaNextTrack,
        Key.MediaPreviousTrack => (int)VirtualKey.MediaPrevTrack,
        Key.MediaStop => (int)VirtualKey.MediaStop,
        Key.MediaPlayPause => (int)VirtualKey.MediaPlayPause,
        Key.LaunchMail => (int)VirtualKey.LaunchMail,
        Key.SelectMedia => (int)VirtualKey.LaunchMediaSelect,
        Key.LaunchApplication1 => (int)VirtualKey.LaunchApp1,
        Key.LaunchApplication2 => (int)VirtualKey.LaunchApp2,
        Key.OemSemicolon => (int)VirtualKey.Oem1,
        Key.OemPlus => (int)VirtualKey.OemPlus,
        Key.OemComma => (int)VirtualKey.OemComma,
        Key.OemMinus => (int)VirtualKey.OemMinus,
        Key.OemPeriod => (int)VirtualKey.OemPeriod,
        Key.OemQuestion => (int)VirtualKey.Oem2,
        Key.OemTilde => (int)VirtualKey.Oem3,
        Key.AbntC1 => (int)VirtualKey.C1,
        Key.AbntC2 => (int)VirtualKey.C2,
        Key.OemOpenBrackets => (int)VirtualKey.Oem4,
        Key.OemPipe => (int)VirtualKey.Oem5,
        Key.OemCloseBrackets => (int)VirtualKey.Oem6,
        Key.OemQuotes => (int)VirtualKey.Oem7,
        Key.Oem8 => (int)VirtualKey.Oem8,
        Key.OemBackslash => (int)VirtualKey.Oem102,
        Key.ImeProcessed => (int)VirtualKey.Processkey,
        Key.OemAttn => (int)VirtualKey.OemAttn,
        Key.OemFinish => (int)VirtualKey.OemFinish,
        Key.OemCopy => (int)VirtualKey.OemCopy,
        Key.OemAuto => (int)VirtualKey.OemAuto,
        Key.OemEnlw => (int)VirtualKey.OemEnlw,
        Key.OemBackTab => (int)VirtualKey.OemBacktab,
        Key.Attn => (int)VirtualKey.Attn,
        Key.CrSel => (int)VirtualKey.Crsel,
        Key.ExSel => (int)VirtualKey.Exsel,
        Key.EraseEof => (int)VirtualKey.Ereof,
        Key.Play => (int)VirtualKey.Play,
        Key.Zoom => (int)VirtualKey.Zoom,
        Key.NoName => (int)VirtualKey.Noname,
        Key.Pa1 => (int)VirtualKey.Pa1,
        Key.OemClear => (int)VirtualKey.OemClear,
        _ => 0,
    };

    /// <summary>Defines Win32 virtual-key codes from the WPF v10.0.0 NativeMethods sources.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Maintainability",
        "SST1201",
        Justification = "Keeps the private Win32 constants together after the public conversion tables that use them.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "RCS1154",
        Justification = "Preserves canonical Win32 numeric order for auditing against the WPF virtual-key tables.")]
    private enum VirtualKey
    {
        /// <summary>The Win32 virtual-key code for Cancel.</summary>
        Cancel = 0x03,
        /// <summary>The Win32 virtual-key code for Back.</summary>
        Back = 0x08,
        /// <summary>The Win32 virtual-key code for Tab.</summary>
        Tab = 0x09,
        /// <summary>The Win32 virtual-key code for Clear.</summary>
        Clear = 0x0C,
        /// <summary>The Win32 virtual-key code for Return.</summary>
        Return = 0x0D,
        /// <summary>The Win32 virtual-key code for Pause.</summary>
        Pause = 0x13,
        /// <summary>The Win32 virtual-key code for Capital.</summary>
        Capital = 0x14,
        /// <summary>The Win32 virtual-key code for Kana.</summary>
        Kana = 0x15,
        /// <summary>The Win32 virtual-key code for Junja.</summary>
        Junja = 0x17,
        /// <summary>The Win32 virtual-key code for Final.</summary>
        Final = 0x18,
        /// <summary>The Win32 virtual-key code for Kanji.</summary>
        Kanji = 0x19,
        /// <summary>The Win32 virtual-key code for Escape.</summary>
        Escape = 0x1B,
        /// <summary>The Win32 virtual-key code for Convert.</summary>
        Convert = 0x1C,
        /// <summary>The Win32 virtual-key code for Nonconvert.</summary>
        Nonconvert = 0x1D,
        /// <summary>The Win32 virtual-key code for Accept.</summary>
        Accept = 0x1E,
        /// <summary>The Win32 virtual-key code for Modechange.</summary>
        Modechange = 0x1F,
        /// <summary>The Win32 virtual-key code for Space.</summary>
        Space = 0x20,
        /// <summary>The Win32 virtual-key code for Prior.</summary>
        Prior = 0x21,
        /// <summary>The Win32 virtual-key code for Next.</summary>
        Next = 0x22,
        /// <summary>The Win32 virtual-key code for End.</summary>
        End = 0x23,
        /// <summary>The Win32 virtual-key code for Home.</summary>
        Home = 0x24,
        /// <summary>The Win32 virtual-key code for Left.</summary>
        Left = 0x25,
        /// <summary>The Win32 virtual-key code for Up.</summary>
        Up = 0x26,
        /// <summary>The Win32 virtual-key code for Right.</summary>
        Right = 0x27,
        /// <summary>The Win32 virtual-key code for Down.</summary>
        Down = 0x28,
        /// <summary>The Win32 virtual-key code for Select.</summary>
        Select = 0x29,
        /// <summary>The Win32 virtual-key code for Print.</summary>
        Print = 0x2A,
        /// <summary>The Win32 virtual-key code for Execute.</summary>
        Execute = 0x2B,
        /// <summary>The Win32 virtual-key code for Snapshot.</summary>
        Snapshot = 0x2C,
        /// <summary>The Win32 virtual-key code for Insert.</summary>
        Insert = 0x2D,
        /// <summary>The Win32 virtual-key code for Delete.</summary>
        Delete = 0x2E,
        /// <summary>The Win32 virtual-key code for Help.</summary>
        Help = 0x2F,
        /// <summary>The Win32 virtual-key code for D0.</summary>
        D0 = 0x30,
        /// <summary>The Win32 virtual-key code for D1.</summary>
        D1 = 0x31,
        /// <summary>The Win32 virtual-key code for D2.</summary>
        D2 = 0x32,
        /// <summary>The Win32 virtual-key code for D3.</summary>
        D3 = 0x33,
        /// <summary>The Win32 virtual-key code for D4.</summary>
        D4 = 0x34,
        /// <summary>The Win32 virtual-key code for D5.</summary>
        D5 = 0x35,
        /// <summary>The Win32 virtual-key code for D6.</summary>
        D6 = 0x36,
        /// <summary>The Win32 virtual-key code for D7.</summary>
        D7 = 0x37,
        /// <summary>The Win32 virtual-key code for D8.</summary>
        D8 = 0x38,
        /// <summary>The Win32 virtual-key code for D9.</summary>
        D9 = 0x39,
        /// <summary>The Win32 virtual-key code for A.</summary>
        A = 0x41,
        /// <summary>The Win32 virtual-key code for B.</summary>
        B = 0x42,
        /// <summary>The Win32 virtual-key code for C.</summary>
        C = 0x43,
        /// <summary>The Win32 virtual-key code for D.</summary>
        D = 0x44,
        /// <summary>The Win32 virtual-key code for E.</summary>
        E = 0x45,
        /// <summary>The Win32 virtual-key code for F.</summary>
        F = 0x46,
        /// <summary>The Win32 virtual-key code for G.</summary>
        G = 0x47,
        /// <summary>The Win32 virtual-key code for H.</summary>
        H = 0x48,
        /// <summary>The Win32 virtual-key code for I.</summary>
        I = 0x49,
        /// <summary>The Win32 virtual-key code for J.</summary>
        J = 0x4A,
        /// <summary>The Win32 virtual-key code for K.</summary>
        K = 0x4B,
        /// <summary>The Win32 virtual-key code for L.</summary>
        L = 0x4C,
        /// <summary>The Win32 virtual-key code for M.</summary>
        M = 0x4D,
        /// <summary>The Win32 virtual-key code for N.</summary>
        N = 0x4E,
        /// <summary>The Win32 virtual-key code for O.</summary>
        O = 0x4F,
        /// <summary>The Win32 virtual-key code for P.</summary>
        P = 0x50,
        /// <summary>The Win32 virtual-key code for Q.</summary>
        Q = 0x51,
        /// <summary>The Win32 virtual-key code for R.</summary>
        R = 0x52,
        /// <summary>The Win32 virtual-key code for S.</summary>
        S = 0x53,
        /// <summary>The Win32 virtual-key code for T.</summary>
        T = 0x54,
        /// <summary>The Win32 virtual-key code for U.</summary>
        U = 0x55,
        /// <summary>The Win32 virtual-key code for V.</summary>
        V = 0x56,
        /// <summary>The Win32 virtual-key code for W.</summary>
        W = 0x57,
        /// <summary>The Win32 virtual-key code for X.</summary>
        X = 0x58,
        /// <summary>The Win32 virtual-key code for Y.</summary>
        Y = 0x59,
        /// <summary>The Win32 virtual-key code for Z.</summary>
        Z = 0x5A,
        /// <summary>The Win32 virtual-key code for Lwin.</summary>
        Lwin = 0x5B,
        /// <summary>The Win32 virtual-key code for Rwin.</summary>
        Rwin = 0x5C,
        /// <summary>The Win32 virtual-key code for Apps.</summary>
        Apps = 0x5D,
        /// <summary>The Win32 virtual-key code for Sleep.</summary>
        Sleep = 0x5F,
        /// <summary>The Win32 virtual-key code for Numpad0.</summary>
        Numpad0 = 0x60,
        /// <summary>The Win32 virtual-key code for Numpad1.</summary>
        Numpad1 = 0x61,
        /// <summary>The Win32 virtual-key code for Numpad2.</summary>
        Numpad2 = 0x62,
        /// <summary>The Win32 virtual-key code for Numpad3.</summary>
        Numpad3 = 0x63,
        /// <summary>The Win32 virtual-key code for Numpad4.</summary>
        Numpad4 = 0x64,
        /// <summary>The Win32 virtual-key code for Numpad5.</summary>
        Numpad5 = 0x65,
        /// <summary>The Win32 virtual-key code for Numpad6.</summary>
        Numpad6 = 0x66,
        /// <summary>The Win32 virtual-key code for Numpad7.</summary>
        Numpad7 = 0x67,
        /// <summary>The Win32 virtual-key code for Numpad8.</summary>
        Numpad8 = 0x68,
        /// <summary>The Win32 virtual-key code for Numpad9.</summary>
        Numpad9 = 0x69,
        /// <summary>The Win32 virtual-key code for Multiply.</summary>
        Multiply = 0x6A,
        /// <summary>The Win32 virtual-key code for Add.</summary>
        Add = 0x6B,
        /// <summary>The Win32 virtual-key code for Separator.</summary>
        Separator = 0x6C,
        /// <summary>The Win32 virtual-key code for Subtract.</summary>
        Subtract = 0x6D,
        /// <summary>The Win32 virtual-key code for Decimal.</summary>
        Decimal = 0x6E,
        /// <summary>The Win32 virtual-key code for Divide.</summary>
        Divide = 0x6F,
        /// <summary>The Win32 virtual-key code for F1.</summary>
        F1 = 0x70,
        /// <summary>The Win32 virtual-key code for F2.</summary>
        F2 = 0x71,
        /// <summary>The Win32 virtual-key code for F3.</summary>
        F3 = 0x72,
        /// <summary>The Win32 virtual-key code for F4.</summary>
        F4 = 0x73,
        /// <summary>The Win32 virtual-key code for F5.</summary>
        F5 = 0x74,
        /// <summary>The Win32 virtual-key code for F6.</summary>
        F6 = 0x75,
        /// <summary>The Win32 virtual-key code for F7.</summary>
        F7 = 0x76,
        /// <summary>The Win32 virtual-key code for F8.</summary>
        F8 = 0x77,
        /// <summary>The Win32 virtual-key code for F9.</summary>
        F9 = 0x78,
        /// <summary>The Win32 virtual-key code for F10.</summary>
        F10 = 0x79,
        /// <summary>The Win32 virtual-key code for F11.</summary>
        F11 = 0x7A,
        /// <summary>The Win32 virtual-key code for F12.</summary>
        F12 = 0x7B,
        /// <summary>The Win32 virtual-key code for F13.</summary>
        F13 = 0x7C,
        /// <summary>The Win32 virtual-key code for F14.</summary>
        F14 = 0x7D,
        /// <summary>The Win32 virtual-key code for F15.</summary>
        F15 = 0x7E,
        /// <summary>The Win32 virtual-key code for F16.</summary>
        F16 = 0x7F,
        /// <summary>The Win32 virtual-key code for F17.</summary>
        F17 = 0x80,
        /// <summary>The Win32 virtual-key code for F18.</summary>
        F18 = 0x81,
        /// <summary>The Win32 virtual-key code for F19.</summary>
        F19 = 0x82,
        /// <summary>The Win32 virtual-key code for F20.</summary>
        F20 = 0x83,
        /// <summary>The Win32 virtual-key code for F21.</summary>
        F21 = 0x84,
        /// <summary>The Win32 virtual-key code for F22.</summary>
        F22 = 0x85,
        /// <summary>The Win32 virtual-key code for F23.</summary>
        F23 = 0x86,
        /// <summary>The Win32 virtual-key code for F24.</summary>
        F24 = 0x87,
        /// <summary>The Win32 virtual-key code for Numlock.</summary>
        Numlock = 0x90,
        /// <summary>The Win32 virtual-key code for Scroll.</summary>
        Scroll = 0x91,
        /// <summary>The Win32 virtual-key code for Shift.</summary>
        Shift = 0x10,
        /// <summary>The Win32 virtual-key code for Lshift.</summary>
        Lshift = 0xA0,
        /// <summary>The Win32 virtual-key code for Rshift.</summary>
        Rshift = 0xA1,
        /// <summary>The Win32 virtual-key code for Control.</summary>
        Control = 0x11,
        /// <summary>The Win32 virtual-key code for Lcontrol.</summary>
        Lcontrol = 0xA2,
        /// <summary>The Win32 virtual-key code for Rcontrol.</summary>
        Rcontrol = 0xA3,
        /// <summary>The Win32 virtual-key code for Menu.</summary>
        Menu = 0x12,
        /// <summary>The Win32 virtual-key code for Lmenu.</summary>
        Lmenu = 0xA4,
        /// <summary>The Win32 virtual-key code for Rmenu.</summary>
        Rmenu = 0xA5,
        /// <summary>The Win32 virtual-key code for BrowserBack.</summary>
        BrowserBack = 0xA6,
        /// <summary>The Win32 virtual-key code for BrowserForward.</summary>
        BrowserForward = 0xA7,
        /// <summary>The Win32 virtual-key code for BrowserRefresh.</summary>
        BrowserRefresh = 0xA8,
        /// <summary>The Win32 virtual-key code for BrowserStop.</summary>
        BrowserStop = 0xA9,
        /// <summary>The Win32 virtual-key code for BrowserSearch.</summary>
        BrowserSearch = 0xAA,
        /// <summary>The Win32 virtual-key code for BrowserFavorites.</summary>
        BrowserFavorites = 0xAB,
        /// <summary>The Win32 virtual-key code for BrowserHome.</summary>
        BrowserHome = 0xAC,
        /// <summary>The Win32 virtual-key code for VolumeMute.</summary>
        VolumeMute = 0xAD,
        /// <summary>The Win32 virtual-key code for VolumeDown.</summary>
        VolumeDown = 0xAE,
        /// <summary>The Win32 virtual-key code for VolumeUp.</summary>
        VolumeUp = 0xAF,
        /// <summary>The Win32 virtual-key code for MediaNextTrack.</summary>
        MediaNextTrack = 0xB0,
        /// <summary>The Win32 virtual-key code for MediaPrevTrack.</summary>
        MediaPrevTrack = 0xB1,
        /// <summary>The Win32 virtual-key code for MediaStop.</summary>
        MediaStop = 0xB2,
        /// <summary>The Win32 virtual-key code for MediaPlayPause.</summary>
        MediaPlayPause = 0xB3,
        /// <summary>The Win32 virtual-key code for LaunchMail.</summary>
        LaunchMail = 0xB4,
        /// <summary>The Win32 virtual-key code for LaunchMediaSelect.</summary>
        LaunchMediaSelect = 0xB5,
        /// <summary>The Win32 virtual-key code for LaunchApp1.</summary>
        LaunchApp1 = 0xB6,
        /// <summary>The Win32 virtual-key code for LaunchApp2.</summary>
        LaunchApp2 = 0xB7,
        /// <summary>The Win32 virtual-key code for Oem1.</summary>
        Oem1 = 0xBA,
        /// <summary>The Win32 virtual-key code for OemPlus.</summary>
        OemPlus = 0xBB,
        /// <summary>The Win32 virtual-key code for OemComma.</summary>
        OemComma = 0xBC,
        /// <summary>The Win32 virtual-key code for OemMinus.</summary>
        OemMinus = 0xBD,
        /// <summary>The Win32 virtual-key code for OemPeriod.</summary>
        OemPeriod = 0xBE,
        /// <summary>The Win32 virtual-key code for Oem2.</summary>
        Oem2 = 0xBF,
        /// <summary>The Win32 virtual-key code for Oem3.</summary>
        Oem3 = 0xC0,
        /// <summary>The Win32 virtual-key code for C1.</summary>
        C1 = 0xC1,
        /// <summary>The Win32 virtual-key code for C2.</summary>
        C2 = 0xC2,
        /// <summary>The Win32 virtual-key code for Oem4.</summary>
        Oem4 = 0xDB,
        /// <summary>The Win32 virtual-key code for Oem5.</summary>
        Oem5 = 0xDC,
        /// <summary>The Win32 virtual-key code for Oem6.</summary>
        Oem6 = 0xDD,
        /// <summary>The Win32 virtual-key code for Oem7.</summary>
        Oem7 = 0xDE,
        /// <summary>The Win32 virtual-key code for Oem8.</summary>
        Oem8 = 0xDF,
        /// <summary>The Win32 virtual-key code for Oem102.</summary>
        Oem102 = 0xE2,
        /// <summary>The Win32 virtual-key code for Processkey.</summary>
        Processkey = 0xE5,
        /// <summary>The Win32 virtual-key code for OemAttn.</summary>
        OemAttn = 0xF0,
        /// <summary>The Win32 virtual-key code for OemFinish.</summary>
        OemFinish = 0xF1,
        /// <summary>The Win32 virtual-key code for OemCopy.</summary>
        OemCopy = 0xF2,
        /// <summary>The Win32 virtual-key code for OemAuto.</summary>
        OemAuto = 0xF3,
        /// <summary>The Win32 virtual-key code for OemEnlw.</summary>
        OemEnlw = 0xF4,
        /// <summary>The Win32 virtual-key code for OemBacktab.</summary>
        OemBacktab = 0xF5,
        /// <summary>The Win32 virtual-key code for Attn.</summary>
        Attn = 0xF6,
        /// <summary>The Win32 virtual-key code for Crsel.</summary>
        Crsel = 0xF7,
        /// <summary>The Win32 virtual-key code for Exsel.</summary>
        Exsel = 0xF8,
        /// <summary>The Win32 virtual-key code for Ereof.</summary>
        Ereof = 0xF9,
        /// <summary>The Win32 virtual-key code for Play.</summary>
        Play = 0xFA,
        /// <summary>The Win32 virtual-key code for Zoom.</summary>
        Zoom = 0xFB,
        /// <summary>The Win32 virtual-key code for Noname.</summary>
        Noname = 0xFC,
        /// <summary>The Win32 virtual-key code for Pa1.</summary>
        Pa1 = 0xFD,
        /// <summary>The Win32 virtual-key code for OemClear.</summary>
        OemClear = 0xFE,
    }
}
