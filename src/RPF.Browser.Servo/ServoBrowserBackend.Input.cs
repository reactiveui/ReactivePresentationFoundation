// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Browser.Servo;

/// <content>Maps presentation input to native browser input.</content>
public sealed partial class ServoBrowserBackend
{
    /// <summary>The DOM right-side key location.</summary>
    private const int RightKeyLocation = 2;

    /// <summary>The length of a WPF top-row digit key name.</summary>
    private const int DigitKeyNameLength = 2;

    /// <summary>The DOM numeric keypad location.</summary>
    private const int NumericKeyLocation = 3;

    /// <summary>The highest supported function key.</summary>
    private const int MaximumFunctionKey = 24;

    /// <summary>The wheel delta for one detent.</summary>
    private const double WheelDetentDelta = 120;

    /// <summary>The number of lines scrolled for one detent.</summary>
    private const int WheelLinesPerDetent = 3;

    /// <summary>The named physical key mappings.</summary>
    private static readonly Dictionary<string, KeyIdentity> NamedKeys = new(StringComparer.Ordinal)
    {
        ["Back"] = new("Backspace", "Backspace", "Backspace", 0),
        ["Tab"] = new("Tab", "Tab", "Tab", 0),
        ["Return"] = new("Enter", "Enter", "Enter", 0),
        ["Enter"] = new("Enter", "Enter", "Enter", 0),
        ["Escape"] = new("Escape", "Escape", "Escape", 0),
        ["Space"] = new(" ", " ", "Space", 0),
        ["Left"] = new("ArrowLeft", "ArrowLeft", "ArrowLeft", 0),
        ["Right"] = new("ArrowRight", "ArrowRight", "ArrowRight", 0),
        ["Up"] = new("ArrowUp", "ArrowUp", "ArrowUp", 0),
        ["Down"] = new("ArrowDown", "ArrowDown", "ArrowDown", 0),
        ["Prior"] = new("PageUp", "PageUp", "PageUp", 0),
        ["PageUp"] = new("PageUp", "PageUp", "PageUp", 0),
        ["Next"] = new("PageDown", "PageDown", "PageDown", 0),
        ["PageDown"] = new("PageDown", "PageDown", "PageDown", 0),
        ["Home"] = new("Home", "Home", "Home", 0),
        ["End"] = new("End", "End", "End", 0),
        ["Insert"] = new("Insert", "Insert", "Insert", 0),
        ["Delete"] = new("Delete", "Delete", "Delete", 0),
        ["Pause"] = new("Pause", "Pause", "Pause", 0),
        ["Capital"] = new("CapsLock", "CapsLock", "CapsLock", 0),
        ["CapsLock"] = new("CapsLock", "CapsLock", "CapsLock", 0),
        ["LeftShift"] = new("Shift", "Shift", "ShiftLeft", 1),
        ["RightShift"] = new("Shift", "Shift", "ShiftRight", RightKeyLocation),
        ["LeftCtrl"] = new("Control", "Control", "ControlLeft", 1),
        ["RightCtrl"] = new("Control", "Control", "ControlRight", RightKeyLocation),
        ["LeftAlt"] = new("Alt", "Alt", "AltLeft", 1),
        ["RightAlt"] = new("Alt", "Alt", "AltRight", RightKeyLocation),
        ["LWin"] = new("Meta", "Meta", "MetaLeft", 1),
        ["RWin"] = new("Meta", "Meta", "MetaRight", RightKeyLocation),
        ["Apps"] = new("ContextMenu", "ContextMenu", "ContextMenu", 0),
        ["Multiply"] = new("*", "*", "NumpadMultiply", NumericKeyLocation),
        ["Add"] = new("+", "+", "NumpadAdd", NumericKeyLocation),
        ["Subtract"] = new("-", "-", "NumpadSubtract", NumericKeyLocation),
        ["Decimal"] = new(".", ".", "NumpadDecimal", NumericKeyLocation),
        ["Divide"] = new("/", "/", "NumpadDivide", NumericKeyLocation),
        ["Oem1"] = new(";", ":", "Semicolon", 0),
        ["OemSemicolon"] = new(";", ":", "Semicolon", 0),
        ["OemPlus"] = new("=", "+", "Equal", 0),
        ["OemComma"] = new(",", "<", "Comma", 0),
        ["OemMinus"] = new("-", "_", "Minus", 0),
        ["OemPeriod"] = new(".", ">", "Period", 0),
        ["Oem2"] = new("/", "?", "Slash", 0),
        ["OemQuestion"] = new("/", "?", "Slash", 0),
        ["Oem3"] = new("`", "~", "Backquote", 0),
        ["OemTilde"] = new("`", "~", "Backquote", 0),
        ["Oem4"] = new("[", "{", "BracketLeft", 0),
        ["OemOpenBrackets"] = new("[", "{", "BracketLeft", 0),
        ["Oem5"] = new("\\", "|", "Backslash", 0),
        ["OemPipe"] = new("\\", "|", "Backslash", 0),
        ["Oem6"] = new("]", "}", "BracketRight", 0),
        ["OemCloseBrackets"] = new("]", "}", "BracketRight", 0),
        ["Oem7"] = new("'", "\"", "Quote", 0),
        ["OemQuotes"] = new("'", "\"", "Quote", 0),
    };

    /// <summary>Stores the held pointer buttons until release or cancellation.</summary>
    private readonly HashSet<int> _pressedPointerButtons = [];

    /// <summary>The device pixels per logical input pixel after the last successful resize.</summary>
    private double _inputScale = 1;

    /// <inheritdoc/>
    public void SetFocus(bool focused)
    {
        VerifyAccess();
        if (_session.RefreshPopupClosure())
        {
            return;
        }

        if (!focused)
        {
            ClearTextCorrelation();
        }

        _session.SetFocused(focused);
    }

    /// <inheritdoc/>
    public void SendPointer(RPF.Presentation.BrowserPointerEvent input)
    {
        VerifyAccess();
        if (_session.RefreshPopupClosure())
        {
            _pressedPointerButtons.Clear();
            return;
        }

        var modifiers = MapModifiers(input.Modifiers);
        var x = input.Position.X * _inputScale;
        var y = input.Position.Y * _inputScale;
        if (input.Action == RPF.Presentation.BrowserPointerAction.Moved)
        {
            _session.PointerMove(x, y, modifiers);
            return;
        }

        if (input.Action == RPF.Presentation.BrowserPointerAction.Pressed)
        {
            _session.PointerPress(x, y, input.Button, modifiers);
            _ = _pressedPointerButtons.Add(input.Button);
            return;
        }

        if (input.Action == RPF.Presentation.BrowserPointerAction.Released)
        {
            _session.PointerRelease(x, y, input.Button, modifiers);
            _ = _pressedPointerButtons.Remove(input.Button);
            return;
        }

        if (input.Action == RPF.Presentation.BrowserPointerAction.Leave)
        {
            _session.PointerLeave(modifiers);
            return;
        }

        if (input.Action == RPF.Presentation.BrowserPointerAction.Canceled)
        {
            CancelPointerGesture(modifiers);
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(input));
    }

    /// <inheritdoc/>
    public bool SendWheel(RPF.Presentation.BrowserWheelEvent input)
    {
        VerifyAccess();
        if (_session.RefreshPopupClosure())
        {
            return false;
        }

        var lines = -input.Delta / WheelDetentDelta * WheelLinesPerDetent;
        _session.Wheel(
            input.Position.X * _inputScale,
            input.Position.Y * _inputScale,
            input.IsHorizontal ? lines : 0,
            input.IsHorizontal ? 0 : lines,
            ServoWheelDeltaMode.Line,
            MapModifiers(input.Modifiers));
        return true;
    }

    /// <summary>Maps WPF modifier flags to DOM modifier flags.</summary>
    /// <param name="modifiers">The WPF flags.</param>
    /// <returns>The native flags.</returns>
    internal static ServoKeyModifiers MapModifiers(System.Windows.Input.ModifierKeys modifiers) =>
        ((modifiers & System.Windows.Input.ModifierKeys.Shift) != 0 ? ServoKeyModifiers.Shift : 0) |
        ((modifiers & System.Windows.Input.ModifierKeys.Control) != 0 ? ServoKeyModifiers.Control : 0) |
        ((modifiers & System.Windows.Input.ModifierKeys.Alt) != 0 ? ServoKeyModifiers.Alt : 0) |
        ((modifiers & System.Windows.Input.ModifierKeys.Windows) != 0 ? ServoKeyModifiers.Meta : 0);

    /// <summary>Maps a physical WPF key to its DOM identity.</summary>
    /// <param name="key">The WPF key.</param>
    /// <param name="modifiers">The held modifiers.</param>
    /// <returns>The DOM key, code, and location; an empty code means unsupported.</returns>
    internal static (string Key, string Code, int Location) MapKey(System.Windows.Input.Key key, System.Windows.Input.ModifierKeys modifiers)
    {
        var name = key.ToString();
        var shifted = (modifiers & System.Windows.Input.ModifierKeys.Shift) != 0;
        if (TryMapCharacterKey(name, shifted, out var characterKey))
        {
            return characterKey;
        }

        if (name.StartsWith("NumPad", StringComparison.Ordinal) && name.Length == 7)
        {
            return (name[6].ToString(), $"Numpad{name[6]}", NumericKeyLocation);
        }

        if (name.StartsWith('F') && int.TryParse(name.AsSpan(1), out var function) && function is >= 1 and <= MaximumFunctionKey)
        {
            return (name, name, 0);
        }

        return NamedKeys.TryGetValue(name, out var identity)
            ? (shifted ? identity.ShiftedKey : identity.Key, identity.Code, identity.Location)
            : (string.Empty, string.Empty, 0);
    }

    /// <summary>Maps letter and digit physical keys.</summary>
    /// <param name="name">The WPF key name.</param>
    /// <param name="shifted">Whether Shift is held.</param>
    /// <param name="identity">The DOM identity when supported.</param>
    /// <returns>Whether the key is a letter or digit.</returns>
    private static bool TryMapCharacterKey(string name, bool shifted, out (string Key, string Code, int Location) identity)
    {
        if (name.Length == 1 && name[0] is >= 'A' and <= 'Z')
        {
            identity = (shifted ? name : name.ToLowerInvariant(), $"Key{name}", 0);
            return true;
        }

        if (name.Length == DigitKeyNameLength && name[0] == 'D' && name[1] is >= '0' and <= '9')
        {
            identity = (shifted ? ")!@#$%^&*("[name[1] - '0'].ToString() : name[1].ToString(), $"Digit{name[1]}", 0);
            return true;
        }

        identity = (string.Empty, string.Empty, 0);
        return false;
    }

    /// <summary>Cancels held browser input before leaving the viewport.</summary>
    /// <param name="modifiers">The modifier snapshot for cancellation.</param>
    private void CancelPointerGesture(ServoKeyModifiers modifiers)
    {
        var held = _pressedPointerButtons.Count != 0;
        _pressedPointerButtons.Clear();
        if (held)
        {
            _session.PointerCancel(modifiers);
            return;
        }

        _session.PointerLeave(modifiers);
    }

    /// <summary>The shifted and unshifted DOM identity of a named key.</summary>
    /// <param name="Key">The unshifted key value.</param>
    /// <param name="ShiftedKey">The shifted key value.</param>
    /// <param name="Code">The physical key code.</param>
    /// <param name="Location">The DOM key location.</param>
    private readonly record struct KeyIdentity(string Key, string ShiftedKey, string Code, int Location);
}
